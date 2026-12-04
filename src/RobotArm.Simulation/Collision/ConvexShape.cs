using System;
using System.Collections.Generic;

namespace RobotArm.Simulation.Collision;

/// <summary>
/// Dışbükey bir katı: destek işlevi (GJK uzaklığı için), işaretli uzaklık (içeride eksi; batma derinliği için) ve
/// çevreleyen küre (uzak çiftleri hızlıca elemek için). Sahne nesneleri ve kol parçaları bu şekillerle anlatılır.
/// </summary>
public abstract class ConvexShape
{
    /// <summary>Çevreleyen kürenin ortası, m.</summary>
    public Vec3 BoundCenter { get; protected set; }

    /// <summary>Çevreleyen kürenin yarıçapı, m.</summary>
    public double BoundRadius { get; protected set; }

    /// <summary>d yönünde en uçtaki nokta, m.</summary>
    public abstract Vec3 Support(Vec3 d);

    /// <summary>Noktanın şekle işaretli uzaklığı, m: dışarıda artı, içeride eksi (en yakın yüzeye).</summary>
    public abstract double SignedDistance(Vec3 p);

    /// <summary>
    /// Şeklin içinden düzenli örnek noktalar (batma derinliğini kestirmek için): varsayılan, çevreleyen küpün n×n×n
    /// ızgarasının şeklin içinde kalan noktaları.
    /// </summary>
    public virtual List<Vec3> Samples(int n)
    {
        List<Vec3> list = new List<Vec3>();
        double r = BoundRadius;
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                for (int k = 0; k < n; k++)
                {
                    Vec3 p = BoundCenter + new Vec3(Grid(i, n), Grid(j, n), Grid(k, n)) * r;
                    if (SignedDistance(p) <= 0.0)
                        list.Add(p);
                }
        return list;
    }

    /// <summary>[−1, 1] aralığının n noktalı ızgarasının i. noktası.</summary>
    protected static double Grid(int i, int n)
    {
        return n <= 1 ? 0.0 : -1.0 + 2.0 * i / (n - 1);
    }
}

/// <summary>Küre (top, müşterinin başı).</summary>
public sealed class SphereShape : ConvexShape
{
    private readonly Vec3 center;
    private readonly double radius;

    /// <summary>Orta ve yarıçapla (m) kurar.</summary>
    public SphereShape(Vec3 center, double radius)
    {
        this.center = center;
        this.radius = radius;
        BoundCenter = center;
        BoundRadius = radius;
    }

    /// <inheritdoc/>
    public override Vec3 Support(Vec3 d) { return center + d.Normalized() * radius; }

    /// <inheritdoc/>
    public override double SignedDistance(Vec3 p) { return (p - center).Length - radius; }
}

/// <summary>Kapsül: bir doğru parçasının çevresinde sabit yarıçaplı katı (boru, çubuk, çember teli).</summary>
public sealed class CapsuleShape : ConvexShape
{
    private readonly Vec3 a, b;
    private readonly double radius;

    /// <summary>Uçlar ve yarıçapla (m) kurar.</summary>
    public CapsuleShape(Vec3 a, Vec3 b, double radius)
    {
        this.a = a;
        this.b = b;
        this.radius = radius;
        BoundCenter = (a + b) * 0.5;
        BoundRadius = (b - a).Length * 0.5 + radius;
    }

    /// <inheritdoc/>
    public override Vec3 Support(Vec3 d)
    {
        return (Vec3.Dot(d, a) >= Vec3.Dot(d, b) ? a : b) + d.Normalized() * radius;
    }

    /// <inheritdoc/>
    public override double SignedDistance(Vec3 p)
    {
        Vec3 ab = b - a;
        double len2 = ab.LengthSquared;
        double t = len2 < 1e-18 ? 0.0 : Math.Max(0.0, Math.Min(1.0, Vec3.Dot(p - a, ab) / len2));
        return (p - (a + ab * t)).Length - radius;
    }
}
