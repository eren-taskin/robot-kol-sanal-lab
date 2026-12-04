using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Simulation;

/// <summary>Sahnedeki bir engel: eksenlere paralel bir kutu (m) ve adı (ör. "pano", "kutu", "engel").</summary>
public class Obstacle
{
    /// <summary>Kutunun alt köşesi, m.</summary>
    public Point3 Min;

    /// <summary>Kutunun üst köşesi, m.</summary>
    public Point3 Max;

    /// <summary>Engelin adı (uyarıda yazılır).</summary>
    public string Name;

    /// <summary>Köşeleri ve adıyla bir engel kurar.</summary>
    public Obstacle(string name, Point3 min, Point3 max)
    {
        Name = name;
        Min = min;
        Max = max;
    }

    /// <summary>Noktanın kutuya uzaklığı, m (içerideyse 0).</summary>
    public double DistanceTo(Point3 p)
    {
        double dx = Math.Max(0.0, Math.Max(Min.X - p.X, p.X - Max.X));
        double dy = Math.Max(0.0, Math.Max(Min.Y - p.Y, p.Y - Max.Y));
        double dz = Math.Max(0.0, Math.Max(Min.Z - p.Z, p.Z - Max.Z));
        return Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}

/// <summary>Bir çarpışma: hangi uzuv hangi engele, nerede.</summary>
public class CollisionHit
{
    /// <summary>Çarpan parça ("ön kol", "bilek", "tutucu", "blok" ...).</summary>
    public string Part;

    /// <summary>Çarpılan engelin adı.</summary>
    public string Obstacle;

    /// <summary>Parçanın engele en çok girdiği nokta, m.</summary>
    public Point3 At;

    /// <summary>Çarpışmanın sözle anlatımı: "ön kol ↔ pano".</summary>
    public string Describe() { return Part + " ↔ " + Obstacle; }
}

/// <summary>
/// Kol ile engeller arasındaki çarpışma denetimi. Uzuvlar kalınlığı olan çizgi parçaları (kapsül) gibi ele alınır:
/// omuz–dirsek, dirsek–bilek ve bilek–uç (tutucu). Taşınan blok da bir küre olarak eklenebilir. Her kapsül
/// boyunca 9 nokta alınır; noktanın engel kutusuna uzaklığı kapsül yarıçapından küçükse çarpışma vardır.
/// Kolun bilerek dokunduğu nesneler (kavranacak blok, masadaki alanlar) engel sayılmaz; masa zaten ayrıca denetlenir.
/// </summary>
public static class ArmCollision
{
    /// <summary>Uzuv kapsüllerinin yarıçapları, m: üst kol, ön kol, tutucu (parmaklar dahil).</summary>
    public static readonly double[] LinkRadiusM = { 0.022, 0.022, 0.028 };

    /// <summary>Uzuvların adları (uyarıda yazılır).</summary>
    public static readonly string[] LinkNames = { "üst kol", "ön kol", "tutucu" };

    private const int SamplesPerLink = 9;

    /// <summary>
    /// Pozdaki ilk çarpışma; çarpışma yoksa null. points: ileri kinematiğin beş noktası (taban, omuz, dirsek, bilek,
    /// uç). carried: taşınan bloğun merkezi (yoksa null), blockHalf: bloğun yarı kenarı.
    /// </summary>
    public static CollisionHit Check(Point3[] points, List<Obstacle> obstacles, Point3 carried, double blockHalf)
    {
        for (int o = 0; obstacles != null && o < obstacles.Count; o++)
        {
            for (int k = 0; k < 3; k++)
            {
                Point3 hit = Touch(points[k + 1], points[k + 2], LinkRadiusM[k], obstacles[o]);
                if (hit != null)
                    return Make(LinkNames[k], obstacles[o], hit);
            }
            if (carried != null && obstacles[o].DistanceTo(carried) < blockHalf)
                return Make("blok", obstacles[o], carried);
        }
        return null;
    }

    // Kapsülün engele değdiği ilk nokta (yoksa null).
    private static Point3 Touch(Point3 a, Point3 b, double radius, Obstacle box)
    {
        for (int j = 0; j < SamplesPerLink; j++)
        {
            double s = (double)j / (SamplesPerLink - 1);
            Point3 p = new Point3(a.X + (b.X - a.X) * s, a.Y + (b.Y - a.Y) * s, a.Z + (b.Z - a.Z) * s);
            if (box.DistanceTo(p) < radius)
                return p;
        }
        return null;
    }

    private static CollisionHit Make(string part, Obstacle o, Point3 at)
    {
        CollisionHit h = new CollisionHit();
        h.Part = part;
        h.Obstacle = o.Name;
        h.At = at;
        return h;
    }
}
