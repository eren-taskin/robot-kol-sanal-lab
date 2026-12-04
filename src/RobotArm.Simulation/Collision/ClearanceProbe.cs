using System;
using System.Collections.Generic;

namespace RobotArm.Simulation.Collision;

/// <summary>Bir çiftin denetimdeki türü.</summary>
public enum PairKind
{
    /// <summary>Kol ya da taşınan nesne ile engel: değmemeli, en az açıklık istenir.</summary>
    Margin,

    /// <summary>Tutucu ile kavranacak nesne: yaklaşması doğaldır, batmamalı.</summary>
    Grip,

    /// <summary>Taşınan nesne ile onu taşıyan yüzey (alırken, bırakırken): değmesi doğaldır, batmamalı.</summary>
    Contact,
}

/// <summary>Bir parça ile bir katı arasındaki ölçüm.</summary>
public class PairReading
{
    /// <summary>Kolun parçası ya da taşınan nesne.</summary>
    public string Part = "";

    /// <summary>Sahnedeki katı.</summary>
    public string Solid = "";

    /// <summary>Çiftin türü.</summary>
    public PairKind Kind;

    /// <summary>En kısa uzaklık, m (kesişiyorlarsa 0).</summary>
    public double DistanceM = double.PositiveInfinity;

    /// <summary>Kesişiyorlarsa batma derinliği kestirimi, m; yoksa 0.</summary>
    public double DepthM;

    /// <summary>Çarpışma mı: engelle kesişme ya da kavranan nesneye veya taşıyan yüzeye izin payından derin batma.</summary>
    public bool IsCollision;

    /// <summary>Kesişmede en derin batan nokta, m (yoksa null).</summary>
    public RobotArm.Simulation.Kinematics.Point3 At;

    /// <summary>Sözle: "sol parmak ↔ koli duvarı".</summary>
    public string Describe() { return Part + " ↔ " + Solid; }
}

/// <summary>
/// Bir anın çarpışma ölçümü: kolun bütün parçaları ve taşınan nesneler, sahnedeki bütün katılarla GJK uzaklığıyla
/// karşılaştırılır. Tabana bağlı parçalar masayla, taşınan nesne tutucuyla karşılaştırılmaz. Çevreleyen küreleri
/// <see cref="PruneM"/>'den uzak çiftler hesaplanmaz.
/// </summary>
public class ClearanceProbe
{
    /// <summary>Kavranan nesneye ya da taşıyan yüzeye izin verilen batma, m (değme sayılır).</summary>
    public const double ContactToleranceM = 0.001;

    /// <summary>Bu uzaklıktan uzak çiftler ölçülmez, m.</summary>
    public const double PruneM = 0.08;

    private const int DepthGrid = 7;

    private double contactToleranceM = ContactToleranceM;

    /// <summary>En küçük açıklıklı engel çifti (yoksa uzaklığı +∞).</summary>
    public PairReading ClosestMargin = new PairReading();

    /// <summary>Tutucunun kavranacak nesneye en yakın olduğu çift.</summary>
    public PairReading ClosestGrip = new PairReading();

    /// <summary>Bu andaki çarpışmalar.</summary>
    public List<PairReading> Collisions = new List<PairReading>();

    /// <summary>Parçaları, taşınan nesneleri ve sahneyi ölçer (izin verilen batma <see cref="ContactToleranceM"/>).</summary>
    public static ClearanceProbe Measure(List<ArmPart> arm, List<SceneSolid> carried, List<SceneSolid> scene)
    {
        return Measure(arm, carried, scene, ContactToleranceM);
    }

    /// <summary>Ölçer; kavranan nesneye ve taşıyan yüzeye contactToleranceM'den (m) derin batma çarpışmadır.</summary>
    public static ClearanceProbe Measure(List<ArmPart> arm, List<SceneSolid> carried, List<SceneSolid> scene, double contactToleranceM)
    {
        ClearanceProbe p = new ClearanceProbe();
        p.contactToleranceM = contactToleranceM;
        foreach (ArmPart part in arm)
        {
            foreach (SceneSolid s in scene)
            {
                if (part.IsBase && s.Name == "masa")
                    continue;
                PairKind kind = part.IsGripper && s.Role == SolidRole.GraspTarget ? PairKind.Grip : PairKind.Margin;
                p.Pair(part.Name, part.Box, s, kind);
            }
        }
        foreach (SceneSolid c in carried)
        {
            foreach (SceneSolid s in scene)
                p.Pair(c.Name, c.Shape, s, s.Role == SolidRole.Support ? PairKind.Contact : PairKind.Margin);
        }
        return p;
    }

    // Bir çifti ölçer ve kaydeder.
    private void Pair(string part, ConvexShape shape, SceneSolid solid, PairKind kind)
    {
        double bound = (shape.BoundCenter - solid.Shape.BoundCenter).Length - shape.BoundRadius - solid.Shape.BoundRadius;
        if (bound > PruneM)
            return;
        PairReading r = new PairReading();
        r.Part = part;
        r.Solid = solid.Name;
        r.Kind = kind;
        r.DistanceM = Gjk.Distance(shape, solid.Shape);
        if (r.DistanceM <= 0.0)
        {
            Vec3 at;
            r.DepthM = Gjk.Penetration(shape, solid.Shape, DepthGrid, out at);
            r.At = at.ToPoint();
            r.IsCollision = kind == PairKind.Margin || r.DepthM > contactToleranceM;
        }
        if (r.IsCollision)
            Collisions.Add(r);
        if (kind == PairKind.Margin && Closer(r, ClosestMargin))
            ClosestMargin = r;
        if (kind == PairKind.Grip && Closer(r, ClosestGrip))
            ClosestGrip = r;
    }

    // a, b'den daha mı yakın (kesişenlerde daha derin olan daha yakın sayılır).
    private static bool Closer(PairReading a, PairReading b)
    {
        return a.DistanceM - a.DepthM < b.DistanceM - b.DepthM;
    }
}
