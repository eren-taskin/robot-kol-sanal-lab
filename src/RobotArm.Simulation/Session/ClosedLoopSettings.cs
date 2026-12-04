using System.Collections.Generic;
using RobotArm.Simulation.Controllers;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>Formda seçilebilen kapalı çevrim görevleri.</summary>
public enum TaskKind
{
    /// <summary>Eklem basamağı.</summary>
    JointStep,

    /// <summary>Eklem uzayında beşinci derece yörünge.</summary>
    JointQuintic,

    /// <summary>Kartezyen hedef (ters kinematik + beşinci derece).</summary>
    Cartesian,

    /// <summary>Çember izleme.</summary>
    Circle,

    /// <summary>A→B taşıma: bloğu A alanından alıp B'ye bırakır ve geri getirir.</summary>
    PickPlace,

    /// <summary>Şekil veya yazı çizme: kol kalemle masadaki kâğıda çizer.</summary>
    Drawing,

    /// <summary>Basket: kol topu kafasının üstünden potaya fırlatır.</summary>
    Basketball,

    /// <summary>Kutuya bırakma: bloğu A'dan alıp kaidenin üstündeki kutuya bırakır.</summary>
    BoxDrop,

    /// <summary>Engelden kaçınma: bloğu A'dan B'ye, aradaki engelin üstünden (veya kaçınma kapalıysa düz) taşır.</summary>
    Obstacle,

    /// <summary>Blokları üst üste dizme: üç bloğu sırayla B'de kule yapar.</summary>
    Stack,

    /// <summary>Reçel paketleme: banttan sırayla gelen dört kavanozu yakalayıp kolinin 2×2 bölmelerine yerleştirir.</summary>
    JamPacking,

    /// <summary>Restoran kapısı: zile basılınca kapıyı açar, müşteriler geçene dek tutar, kapatır.</summary>
    Door,
}

/// <summary>
/// Kapalı çevrim deneyinin bütün ayarları: kontrolcü ve kazançları, kontrolcünün tahmini yükü, örnekleme süresi,
/// algılayıcı, eyleyici ve görev. Gerçek kol (tesis) LabSession'daki parametre ve yükle kurulur; buradaki tahmini
/// yük yalnız kontrolcünün kendi modeline girer, böylece model uyumsuzluğu (gerçek yük ≠ tahmini yük) denenebilir.
/// </summary>
public class ClosedLoopSettings
{
    /// <summary>Seçilen kontrolcü.</summary>
    public ControllerKind Controller { get; set; } = ControllerKind.ComputedTorque;

    /// <summary>PID kazançları.</summary>
    public PidGains Pid { get; set; } = PidGains.Default();

    /// <summary>Hesaplanmış tork kazançları.</summary>
    public ComputedTorqueGains ComputedTorque { get; set; } = ComputedTorqueGains.Default();

    /// <summary>STSMC kazançları.</summary>
    public SuperTwistingGains SuperTwisting { get; set; } = SuperTwistingGains.Default();

    /// <summary>FF-STSMC kazançları (varsayılanı STSMC ile aynı).</summary>
    public SuperTwistingGains FeedForward { get; set; } = SuperTwistingGains.Default();

    /// <summary>PD + yerçekimi kazançları.</summary>
    public PdGravityGains PdGravity { get; set; } = PdGravityGains.Default();

    /// <summary>PS-STSMC kazançları ve yük kestiricisinin ayarları.</summary>
    public PayloadSignatureGains PayloadSignature { get; set; } = PayloadSignatureGains.Default();

    /// <summary>PD + yerçekimi kontrolcüsünde ĝ(q) ileri beslemesi açık mı (koşu sırasında da değiştirilebilir).</summary>
    public bool GravityFeedForward { get; set; } = true;

    /// <summary>Kontrolcünün modelindeki (tahmini) yük kütlesi, kg. Gerçek yükten farklıysa model yanlıştır.</summary>
    public double EstimatedPayloadKg { get; set; }

    /// <summary>Model hatası deneyi: kontrolcünün modelinde uzuv kütlelerinin ve eylemsizliklerinin çarpanı (varsayılan 1, hatasız).</summary>
    public double ModelMassScale { get; set; } = 1.0;

    /// <summary>Model hatası deneyi: kontrolcünün modelinde sürtünme katsayılarının çarpanı (varsayılan 1, hatasız).</summary>
    public double ModelFrictionScale { get; set; } = 1.0;

    /// <summary>Görevden yük bilgisi (yalnız test): taşınan nesnenin kütlesi kavrayınca modele yazılır (bkz. IModelPayload).</summary>
    public bool TaskPayloadOracle { get; set; }

    /// <summary>Örnekleme süresi Ts, s (varsayılan 2 ms).</summary>
    public double SamplePeriodS { get; set; } = 0.002;

    /// <summary>Algılayıcı türü.</summary>
    public SensorKind Sensor { get; set; } = SensorKind.Perfect;

    /// <summary>Kodlayıcının tur başına sayımı.</summary>
    public int EncoderCounts { get; set; } = 4096;

    /// <summary>Açı gürültüsünün standart sapması σ, rad.</summary>
    public double NoiseStdDevRad { get; set; }

    /// <summary>Gürültü tohumu.</summary>
    public int NoiseSeed { get; set; } = 1;

    /// <summary>Eyleyici türü.</summary>
    public ActuatorKind Actuator { get; set; } = ActuatorKind.IdealTorque;

    /// <summary>Seçilen görev.</summary>
    public TaskKind Task { get; set; } = TaskKind.JointQuintic;

    /// <summary>Basamak ve beşinci derece görevlerinin hedef eklem açıları, rad.</summary>
    public double[] TargetQRad { get; set; } = new double[] { 0.5, -0.2, 0.2, 0.8 };

    /// <summary>Basamak anı veya hareketin başlama anı t0, s.</summary>
    public double StartTimeS { get; set; } = 0.0;

    /// <summary>Noktadan noktaya hareketin süresi T, s.</summary>
    public double MotionDurationS { get; set; } = 2.0;

    /// <summary>Kartezyen hedef konumu, m.</summary>
    public Point3 CartesianTarget { get; set; } = new Point3(0.2, 0.05, 0.15);

    /// <summary>Kartezyen hedefte ve çemberde takım eğimi ψ, rad.</summary>
    public double PitchRad { get; set; }

    /// <summary>Ters kinematik dirsek dalı (true: yukarı).</summary>
    public bool ElbowUp { get; set; } = true;

    /// <summary>Çemberin merkezi, m.</summary>
    public Point3 CircleCenter { get; set; } = new Point3(0.2, 0.0, 0.15);

    /// <summary>Çemberin yarıçapı, m.</summary>
    public double CircleRadiusM { get; set; } = 0.03;

    /// <summary>Çemberin düzlemi.</summary>
    public CirclePlane CirclePlane { get; set; } = CirclePlane.Vertical;

    /// <summary>Bir turun süresi, s.</summary>
    public double CirclePeriodS { get; set; } = 4.0;

    /// <summary>Çembere yaklaşma süresi, s.</summary>
    public double CircleApproachS { get; set; } = 2.0;

    /// <summary>Çemberde açısal hızın yumuşak başlama süresi, s.</summary>
    public double CircleRampS { get; set; } = 2.0;

    /// <summary>
    /// Al-bırak: açıksa kol yüksüz başlar ve <see cref="PickTimeS"/> anında oturumdaki yük kütlesini kavrar.
    /// Kontrolcünün tahmini yükü (<see cref="EstimatedPayloadKg"/>) değişmez.
    /// </summary>
    public bool PickAndPlace { get; set; }

    /// <summary>Al-bırakta yükün kavrandığı an, s.</summary>
    public double PickTimeS { get; set; } = 1.0;

    /// <summary>A→B taşıma ve çizim görevlerinde başlangıç noktasına eklem uzayında yaklaşma süresi, s.</summary>
    public double PlanApproachS { get; set; } = 2.0;

    /// <summary>A→B taşıma görevinde taşınan bloğun kütlesi, kg. Kontrolcünün tahmini yükü değişmez.</summary>
    public double BlockMassKg { get; set; } = 0.1;

    /// <summary>Çizim görevinde çizilecek şekil.</summary>
    public DrawingShape DrawingShape { get; set; } = DrawingShape.Star;

    /// <summary>Çizim görevinde şekil "Yazı" ise yazılacak metin.</summary>
    public string DrawingText { get; set; } = "KON445E";

    /// <summary>Serbest çizimin ham çizgileri (taban çerçevesinde x, y çiftleri, m); boş liste = çizim yok.</summary>
    public List<double[]> Sketch { get; set; } = new List<double[]>();

    /// <summary>Basket görevinde potanın tabandan uzaklığı, m.</summary>
    public double HoopDistanceM { get; set; } = 0.40;

    /// <summary>Basket görevinde çemberin yüksekliği, m.</summary>
    public double HoopHeightM { get; set; } = 0.25;

    /// <summary>Basket topunun kütlesi, kg (bırakılana dek tesisin yüküne eklenir).</summary>
    public double BallMassKg { get; set; } = 0.03;

    /// <summary>Engelden kaçınma görevinde engelin yüksekliği, m.</summary>
    public double ObstacleHeightM { get; set; } = 0.10;

    /// <summary>Engelden kaçınma açık mı (kapalıysa blok düz taşınır ve engele çarpar).</summary>
    public bool AvoidObstacle { get; set; } = true;

    /// <summary>Reçel paketlemede bandın hızı, m/s.</summary>
    public double BeltSpeedMps { get; set; } = 0.04;

    /// <summary>Otomatik dürtme açık mı: koşunun <see cref="PushTimeS"/> anında kola varsayılan itme uygulanır.</summary>
    public bool PushEnabled { get; set; }

    /// <summary>Otomatik dürtme anı, s.</summary>
    public double PushTimeS { get; set; } = 3.0;

    /// <summary>A→B taşıma ve kutuya bırakmada bloğun başlangıç yerinin x'i, m (varsayılan A alanı: 17 cm, +40°).</summary>
    public double BlockStartXM { get; set; } = PickPlacePlan.SpotA().X;

    /// <summary>A→B taşıma ve kutuya bırakmada bloğun başlangıç yerinin y'si, m.</summary>
    public double BlockStartYM { get; set; } = PickPlacePlan.SpotA().Y;

    /// <summary>Bloğun başlangıç yeri (masada, z = 0), m.</summary>
    public Point3 BlockStart() { return new Point3(BlockStartXM, BlockStartYM, 0.0); }

    /// <summary>Kutuya bırakma görevinde kutunun altındaki kaidenin yüksekliği, m.</summary>
    public double BoxPedestalM { get; set; } = 0.06;

    /// <summary>Kapı görevinde müşterinin zile kendiliğinden bastığı an, s; negatifse yalnız arayüzdeki düğmeyle.</summary>
    public double DoorAutoPressS { get; set; } = 1.0;

    /// <summary>Kapı görevinde zile basan gruptaki müşteri sayısı (1–5).</summary>
    public int DoorCustomers { get; set; } = 2;

    /// <summary>Derin kopya: Reset'te kopya kullanılır, form ayarları değiştirse de koşu etkilenmez.</summary>
    public ClosedLoopSettings Clone()
    {
        ClosedLoopSettings c = (ClosedLoopSettings)MemberwiseClone();
        c.Pid = Pid.Clone();
        c.ComputedTorque = ComputedTorque.Clone();
        c.SuperTwisting = SuperTwisting.Clone();
        c.FeedForward = FeedForward.Clone();
        c.PdGravity = PdGravity.Clone();
        c.PayloadSignature = PayloadSignature.Clone();
        c.Sketch = new List<double[]>();
        for (int k = 0; k < Sketch.Count; k++)
            c.Sketch.Add((double[])Sketch[k].Clone());
        c.TargetQRad = (double[])TargetQRad.Clone();
        c.CartesianTarget = new Point3(CartesianTarget.X, CartesianTarget.Y, CartesianTarget.Z);
        c.CircleCenter = new Point3(CircleCenter.X, CircleCenter.Y, CircleCenter.Z);
        return c;
    }
}
