using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Çemberin altındaki esnek file. File üst üste halkalardan oluşur: 0. halka çembere bağlıdır ve kımıldamaz, alttakiler
/// hafif düğüm halkalarıdır. Her halkanın dört serbestliği vardır: yarıçap şişmesi, aşağı uzama ve yatayda iki
/// yönde sallanma; her biri yayla geri çekilir ve sönümlenir (yaklaşık 4 Hz'de titreşir). İpler komşu halkalar arasında
/// çapraz gider ve baklava örgüsü kurar. Filenin alt ağzı toptan dardır: top geçerken fileyi iter, file topa
/// sürtünür ve onu yavaşlatır, sonra sallanarak yerine döner ("şuf" sesi veren gerçek file gibi).
/// </summary>
public class HoopNet
{
    /// <summary>Halka sayısı (0. halka çemberdir).</summary>
    public const int Rings = 6;

    /// <summary>Bir halkadaki düğüm (ip) sayısı.</summary>
    public const int Strands = 12;

    /// <summary>Filenin boyu (çemberden alt ağza), m.</summary>
    public const double DepthM = 0.075;

    /// <summary>Alt ağzın yarıçapı, m (topun yarıçapından küçük: top fileye sürtünerek geçer).</summary>
    public const double BottomRadiusM = 0.017;

    private const double RingMassKg = 0.003;          // bir düğüm halkasının kütlesi
    private const double OmegaRadPerS = 25.0;         // halkanın sallanmadaki doğal açısal frekansı (≈ 4 Hz)
    private const double DropOmegaRadPerS = 60.0;     // aşağı uzama daha serttir
    private const double BulgeOmegaRadPerS = 120.0;   // şişme daha serttir: ipler pek uzamaz
    private const double DampingRatio = 0.12;
    private const double ContactStiffnessNpm = 60.0;  // topun fileye bastırma yayı
    private const double Friction = 0.8;              // ip ile top arasındaki sürtünme katsayısı

    private readonly Hoop hoop;
    private readonly double[] bulge = new double[Rings], bulgeV = new double[Rings];
    private readonly double[] drop = new double[Rings], dropV = new double[Rings];
    private readonly double[] swayX = new double[Rings], swayXV = new double[Rings];
    private readonly double[] swayY = new double[Rings], swayYV = new double[Rings];

    /// <summary>Potanın filesini durgun olarak kurar.</summary>
    public HoopNet(Hoop hoop)
    {
        this.hoop = hoop;
    }

    /// <summary>Son adımda top fileye değdi mi.</summary>
    public bool Touching { get; private set; }

    /// <summary>Top fileye hiç değdi mi.</summary>
    public bool EverTouched { get; private set; }

    /// <summary>k. halkanın durgun yarıçapı, m: gerçek file gibi üstte hızlı, altta yavaş daralır.</summary>
    public static double RestRadius(int k)
    {
        double u = 1.0 - (double)k / (Rings - 1);
        return BottomRadiusM + (Hoop.RimRadiusM - BottomRadiusM) * u * u;
    }

    /// <summary>k. halkanın durgun yüksekliği, m.</summary>
    public double RestZ(int k)
    {
        return hoop.Center.Z - DepthM * k / (Rings - 1);
    }

    /// <summary>Halkaların durgun duruştan en büyük sapması, m (file ne kadar oynuyor).</summary>
    public double Motion()
    {
        double m = 0.0;
        for (int k = 1; k < Rings; k++)
            m = Math.Max(m, Math.Abs(bulge[k]) + Math.Abs(drop[k]) + Math.Abs(swayX[k]) + Math.Abs(swayY[k]));
        return m;
    }

    /// <summary>k. halkadaki j. düğümün yeri, m. Tek halkalar yarım adım döndürülür (baklava örgüsü).</summary>
    public Point3 Node(int k, int j)
    {
        double a = 2.0 * Math.PI * (j + 0.5 * (k % 2)) / Strands, r = RestRadius(k) + bulge[k];
        return new Point3(hoop.Center.X + swayX[k] + r * Math.Cos(a), hoop.Center.Y + swayY[k] + r * Math.Sin(a), RestZ(k) - drop[k]);
    }

    /// <summary>İpler, uç uca nokta çiftleri olarak (çizim için): her düğüm alttaki halkanın iki komşu düğümüne bağlıdır.</summary>
    public List<Point3> Segments()
    {
        List<Point3> list = new List<Point3>();
        for (int k = 0; k + 1 < Rings; k++)
        {
            for (int j = 0; j < Strands; j++)
            {
                int left = k % 2 == 0 ? (j + Strands - 1) % Strands : j, right = k % 2 == 0 ? j : (j + 1) % Strands;
                Point3 here = Node(k, j);
                list.Add(here);
                list.Add(Node(k + 1, left));
                list.Add(here);
                list.Add(Node(k + 1, right));
            }
        }
        return list;
    }

    /// <summary>
    /// Bir zaman adımı: top (merkez p, hız v, kütle m) fileye bastırıyorsa file topu içeri iter ve sürtünmeyle
    /// yavaşlatır (topun hızı v'de değiştirilir), halkalar itilir; sonra halkalar yaylarıyla dt kadar ilerletilir.
    /// </summary>
    public void Step(Point3 p, double[] v, double ballRadiusM, double ballMassKg, double dt)
    {
        Touching = false;
        for (int k = 1; k < Rings; k++)
            Contact(k, p, v, ballRadiusM, ballMassKg, dt);
        EverTouched |= Touching;
        double w2 = OmegaRadPerS * OmegaRadPerS, c = 2.0 * DampingRatio * OmegaRadPerS;
        for (int k = 1; k < Rings; k++)
        {
            Spring(ref bulge[k], ref bulgeV[k], BulgeOmegaRadPerS * BulgeOmegaRadPerS, 2.0 * DampingRatio * BulgeOmegaRadPerS, dt);
            Spring(ref drop[k], ref dropV[k], DropOmegaRadPerS * DropOmegaRadPerS, 2.0 * DampingRatio * DropOmegaRadPerS, dt);
            Spring(ref swayX[k], ref swayXV[k], w2, c, dt);
            Spring(ref swayY[k], ref swayYV[k], w2, c, dt);
        }
    }

    // k. halka ile top: topun o yükseklikteki yatay kesiti halkanın dışına taşıyorsa temas vardır.
    private void Contact(int k, Point3 p, double[] v, double radius, double mass, double dt)
    {
        double dz = p.Z - (RestZ(k) - drop[k]);
        if (Math.Abs(dz) >= radius)
            return;
        double w = Math.Sqrt(radius * radius - dz * dz);
        double rx = p.X - (hoop.Center.X + swayX[k]), ry = p.Y - (hoop.Center.Y + swayY[k]), rho = Math.Sqrt(rx * rx + ry * ry);
        double ring = RestRadius(k) + bulge[k];
        bool inside = rho < ring;   // topun merkezi filenin içinde mi (içeriden ya da dışarıdan bastırır)
        double pen = inside ? rho + w - ring : ring + w - rho;
        if (pen <= 0.0)
            return;
        Touching = true;
        double side = inside ? 1.0 : -1.0;   // ipin topa uyguladığı kuvvet: içerideyse merkeze, dışarıdaysa dışarı
        double ux = side * (rho > 1e-9 ? rx / rho : 1.0), uy = side * (rho > 1e-9 ? ry / rho : 0.0);
        double f = ContactStiffnessNpm * pen;                       // ipin topa bastırma kuvveti, N
        double rel = v[2] + dropV[k];                               // topun halkaya göre düşey hızı (halka −dropV ile iner)
        double ff = Friction * f * rel / (Math.Abs(rel) + 0.05);    // sürtünme, yumuşatılmış işaretle
        v[0] -= f / mass * ux * dt;
        v[1] -= f / mass * uy * dt;
        v[2] -= ff / mass * dt;
        bulgeV[k] += 0.5 * side * f / RingMassKg * dt;              // kuvvetin yarısı halkayı şişirir (ya da içe göçertir),
        swayXV[k] += 0.5 * f / RingMassKg * ux * dt;                // yarısı topun bastırdığı yöne kaydırır
        swayYV[k] += 0.5 * f / RingMassKg * uy * dt;
        dropV[k] -= ff / RingMassKg * dt;                           // top inerken fileyi aşağı çeker
    }

    // Sönümlü yay: x'' = −ω²x − c x', yarı örtük Euler.
    private static void Spring(ref double x, ref double xv, double w2, double c, double dt)
    {
        xv += (-w2 * x - c * xv) * dt;
        x += xv * dt;
    }
}
