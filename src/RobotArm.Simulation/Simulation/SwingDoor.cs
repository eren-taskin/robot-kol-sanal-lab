using System;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Restoran girişinin 1:10 ölçekli maketindeki menteşeli kapı. Duvar y = HingeY doğrusu boyuncadır; kol duvarın içinde
/// (y &lt; HingeY) durur. Kapı kapalıyken menteşeden +x yönünde uzanır ve içeri doğru (kola doğru, −y yönüne) açılır:
/// açı θ = 0 kapalı, θ = 90° duvara dik. Kapının iç yüzünde dik bir tutamak çubuğu vardır; tutucu çubuğu kavrar.
/// </summary>
/// <remarks>
/// Fizik: I θ̈ = τ_tutucu − τ_kapatıcı − τ_menteşe. Kapatıcı (kapı amortisörü) kapıyı kapalı konuma çeker:
/// τ = τ0 + k θ + c θ̇. Menteşede viskoz ve yumuşatılmış Coulomb sürtünmesi vardır. Tutucu ile çubuk arasındaki
/// kavrama sert bir yay-sönümleyicidir (yalnız yatayda; tutucu çubuk boyunca düşeyde serbestçe kayar). Kapı
/// θ = 0'daki kasaya ve OpenStopRad'daki duvar takozuna çarpar. Adım: yarı örtük Euler, kolun çözücü adımıyla.
/// </remarks>
public class SwingDoor
{
    /// <summary>
    /// Menteşenin x konumu, m. Menteşe, duvar uzaklığı ve tutamağın kapıdan açıklığı birlikte seçilmiştir: tutucunun
    /// gerçek parça modelleri (gövde, ray, parmaklar) bütün döngü boyunca kapıya ve duvara en az 10 mm uzak kalır
    /// (DoorClearanceTests). Eski yerleşimde (menteşe 18 cm, duvar 10 cm, açıklık 2 cm) parmaklar kapıya giriyordu.
    /// </summary>
    public const double HingeX = 0.12;

    /// <summary>Menteşenin (ve duvarın) y konumu, m: kol tabanı duvardan 22 cm içeride.</summary>
    public const double HingeY = 0.22;

    /// <summary>Kapının genişliği (menteşeden serbest kenara), m. Gerçekte 1,0 m.</summary>
    public const double WidthM = 0.10;

    /// <summary>Kapının yüksekliği, m. Gerçekte 2,1 m.</summary>
    public const double HeightM = 0.21;

    /// <summary>Tutamak çubuğunun menteşeye uzaklığı (kapı boyunca), m.</summary>
    public const double HandleRadiusM = 0.08;

    /// <summary>
    /// Tutamak çubuğunun kapının iç yüzünden uzaklığı, m: büyük bir çekme kolu. Tutucu kapıya yan yan yaklaştığı için
    /// (4 eklemli kolun tutucusu hep tabandan dışarı bakar) parmaklar ile kapı arasında bu kadar yer gerekir: kapıya
    /// yakın parmak kanattan en az 10 mm uzak kalır.
    /// </summary>
    public const double HandleOffsetM = 0.056;

    /// <summary>Tutamak çubuğunun orta yüksekliği, m. Gerçekte 1,0 m.</summary>
    public const double HandleZM = 0.10;

    /// <summary>Tutamak çubuğunun yarı boyu, m; tutucu bu aralıkta çubuk boyunca kayabilir.</summary>
    public const double HandleHalfLengthM = 0.035;

    /// <summary>Duvar takozunun açısı, rad (100°).</summary>
    public const double OpenStopRad = 100.0 * Math.PI / 180.0;

    /// <summary>Kapı kütlesi, kg (5 mm kalın, 0,10 × 0,21 m'lik hafif ahşap panel).</summary>
    public const double MassKg = 0.08;

    /// <summary>Menteşe eksenine göre eylemsizlik, kg·m²: ince panel için m w²/3.</summary>
    public static readonly double InertiaKgM2 = MassKg * WidthM * WidthM / 3.0;

    private const double CloserPreloadNm = 0.005;      // kapatıcının kapalıyken bile uyguladığı ön yük τ0
    private const double CloserStiffnessNmPerRad = 0.015;
    private const double CloserDampingNmsPerRad = 0.004;   // kritik sönüme yakın: 90°'den bırakılan kapı ≈ 0,5 s'de kapanır
    private const double HingeViscousNmsPerRad = 0.0002;
    private const double HingeCoulombNm = 0.001;
    private const double HingeSmoothingRadPerS = 0.05;
    private const double ClosedRestitution = 0.1;      // kasaya çarpınca hızın geri dönen payı
    private const double StopRestitution = 0.3;        // duvar takozuna (lastik) çarpınca

    /// <summary>Kavrama yayının sertliği, N/m.</summary>
    public const double GripStiffnessNPerM = 1500.0;

    /// <summary>Kavrama yayının sönümü, N·s/m.</summary>
    public const double GripDampingNsPerM = 10.0;

    /// <summary>Tutucu çubuğa bu yatay uzaklıktan yakınsa kapanınca çubuğu yakalar, m.</summary>
    public const double CaptureDistanceM = 0.012;

    /// <summary>Kavrama bu yatay uzamayı aşarsa çubuk tutucudan kayıp kurtulur, m.</summary>
    public const double SlipDistanceM = 0.02;

    /// <summary>Kapı açısı θ, rad (0 kapalı).</summary>
    public double AngleRad { get; private set; }

    /// <summary>Kapının açısal hızı θ̇, rad/s.</summary>
    public double RateRadPerS { get; private set; }

    /// <summary>Tutucu çubuğu kavramış mı.</summary>
    public bool Grasped { get; private set; }

    /// <summary>Çubuk koşu sırasında tutucudan kaydı mı.</summary>
    public bool Slipped { get; private set; }

    /// <summary>Tutucunun kapıya uyguladığı yatay kuvvet (son adım), N; z bileşeni her zaman 0.</summary>
    public Point3 GripForce { get; private set; } = new Point3(0.0, 0.0, 0.0);

    /// <summary>Kapının koşu boyunca ulaştığı en büyük açı, rad.</summary>
    public double MaxAngleRad { get; private set; }

    /// <summary>θ açısındaki tutamak çubuğunun orta noktası, m.</summary>
    public static Point3 HandleAt(double angleRad)
    {
        double ux = Math.Cos(angleRad), uy = -Math.Sin(angleRad);   // kapı boyunca birim vektör (φ = −θ)
        double nx = -Math.Sin(angleRad), ny = -Math.Cos(angleRad);  // iç yüzün normali (kola bakar)
        return new Point3(HingeX + HandleRadiusM * ux + HandleOffsetM * nx,
                          HingeY + HandleRadiusM * uy + HandleOffsetM * ny, HandleZM);
    }

    /// <summary>Kapı serbest kenarının θ açısındaki konumu (yerde), m; 3B çizim için.</summary>
    public static Point3 EdgeAt(double angleRad)
    {
        return new Point3(HingeX + WidthM * Math.Cos(angleRad), HingeY - WidthM * Math.Sin(angleRad), 0.0);
    }

    /// <summary>
    /// Takım noktası p ve hızı v ile tutucunun kapıya uyguladığı yatay kuvvet, N. Kavrama yoksa sıfır. Uzama
    /// SlipDistanceM'yi aşar veya tutucu çubuğun boyundan çıkarsa çubuk kurtulur (Slipped).
    /// </summary>
    public Point3 ForceFromGripper(Point3 p, Point3 v)
    {
        GripForce = new Point3(0.0, 0.0, 0.0);
        if (!Grasped)
            return GripForce;
        Point3 h = HandleAt(AngleRad);
        double dx = p.X - h.X, dy = p.Y - h.Y;
        if (Math.Sqrt(dx * dx + dy * dy) > SlipDistanceM || Math.Abs(p.Z - HandleZM) > HandleHalfLengthM)
        {
            Grasped = false;
            Slipped = true;
            return GripForce;
        }
        // Çubuğun hızı: ḣ = θ̇ · dh/dθ (çubuk menteşe çevresinde döner).
        Point3 hp = HandleAt(AngleRad + 1e-6), hm = HandleAt(AngleRad - 1e-6);
        double hvx = RateRadPerS * (hp.X - hm.X) / 2e-6, hvy = RateRadPerS * (hp.Y - hm.Y) / 2e-6;
        GripForce = new Point3(GripStiffnessNPerM * dx + GripDampingNsPerM * (v.X - hvx),
                               GripStiffnessNPerM * dy + GripDampingNsPerM * (v.Y - hvy), 0.0);
        return GripForce;
    }

    /// <summary>Tutucu kapanırken çağrılır: takım noktası çubuğa yeterince yakınsa çubuk kavranır.</summary>
    public bool TryGrasp(Point3 p)
    {
        Point3 h = HandleAt(AngleRad);
        double dx = p.X - h.X, dy = p.Y - h.Y;
        if (Math.Sqrt(dx * dx + dy * dy) <= CaptureDistanceM && Math.Abs(p.Z - HandleZM) <= HandleHalfLengthM)
            Grasped = true;
        return Grasped;
    }

    /// <summary>Tutucu açılınca çubuk bırakılır; kapıyı artık yalnız kapatıcı ve menteşe etkiler.</summary>
    public void Release()
    {
        Grasped = false;
    }

    /// <summary>Kapıyı h saniye ilerletir; tutucunun kuvveti adım boyunca sabittir (ForceFromGripper'ın sonucu).</summary>
    public void Advance(double h)
    {
        Point3 hnd = HandleAt(AngleRad);
        // Kuvvetin menteşeye göre momenti (z bileşeni). θ, −z yönünde döndüğü için işaret ters çevrilir.
        double leverX = hnd.X - HingeX, leverY = hnd.Y - HingeY;
        double gripTorque = -(leverX * GripForce.Y - leverY * GripForce.X);
        double closer = CloserPreloadNm + CloserStiffnessNmPerRad * AngleRad + CloserDampingNmsPerRad * RateRadPerS;
        double hinge = HingeViscousNmsPerRad * RateRadPerS + HingeCoulombNm * Math.Tanh(RateRadPerS / HingeSmoothingRadPerS);
        double accel = (gripTorque - closer - hinge) / InertiaKgM2;
        RateRadPerS += h * accel;
        AngleRad += h * RateRadPerS;
        Bounce();
        MaxAngleRad = Math.Max(MaxAngleRad, AngleRad);
    }

    /// <summary>Kapıyı verilen açıda durur hâlde başlatır (testler ve sıfırlama için).</summary>
    public void Set(double angleRad, double rateRadPerS)
    {
        AngleRad = angleRad;
        RateRadPerS = rateRadPerS;
    }

    // Kasa (θ = 0) ve duvar takozu (θ = OpenStopRad): kapı içeri giremez, hız kısalarak geri döner.
    private void Bounce()
    {
        if (AngleRad < 0.0)
        {
            AngleRad = 0.0;
            if (RateRadPerS < 0.0)
                RateRadPerS = -ClosedRestitution * RateRadPerS;
        }
        else if (AngleRad > OpenStopRad)
        {
            AngleRad = OpenStopRad;
            if (RateRadPerS > 0.0)
                RateRadPerS = -StopRestitution * RateRadPerS;
        }
    }
}
