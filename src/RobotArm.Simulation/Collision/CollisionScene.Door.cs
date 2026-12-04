using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Collision;

/// <summary>
/// Basket potası ve restoran kapısının katıları (TaskProps3D, DoorProps3D ve Restaurant3D'deki ölçülerle). Çemberin
/// halkası dışbükey olmadığından 24 kısa kapsülle, file yumuşak olduğundan hiç anlatılmaz.
/// </summary>
public static partial class CollisionScene
{
    private const int RimSegments = 24;
    private const double HandleLegFraction = 0.8;   // tutamak ayaklarının çubuk ortasına uzaklığı, yarı boyun kesri

    // Pota: direk, direği panoya bağlayan boru, pano, çember halkası ve çemberi panoya bağlayan çubuk.
    private static void AddHoop(LabSession s, List<SceneSolid> list)
    {
        Hoop h = TaskGeometry.Hoop(s.Closed);
        double mid = 0.5 * (h.BoardBottomZ + h.BoardTopZ), cz = h.Center.Z;
        list.Add(new SceneSolid("pota direği", DiscHullShape.Upright(new Vec3(h.PoleX, 0, 0), Hoop.PoleRadiusM, h.BoardTopZ - 0.02),
            SolidRole.Obstacle));
        list.Add(new SceneSolid("pota direği", new CapsuleShape(new Vec3(h.PoleX, 0, mid), new Vec3(h.BoardX + 0.006, 0, mid), 0.006),
            SolidRole.Obstacle));
        list.Add(new SceneSolid("pano", OrientedBox.Aabb(h.BoardX, -Hoop.BoardHalfWidthM, h.BoardBottomZ, h.BoardX + 0.01,
            Hoop.BoardHalfWidthM, h.BoardTopZ), SolidRole.Obstacle));
        double ring = Hoop.RimRadiusM + Hoop.RimTubeM;
        for (int k = 0; k < RimSegments; k++)
        {
            double a0 = 2 * Math.PI * k / RimSegments, a1 = 2 * Math.PI * (k + 1) / RimSegments;
            list.Add(new SceneSolid("çember", new CapsuleShape(new Vec3(h.Center.X + ring * Math.Cos(a0), ring * Math.Sin(a0), cz),
                new Vec3(h.Center.X + ring * Math.Cos(a1), ring * Math.Sin(a1), cz), Hoop.RimTubeM), SolidRole.Obstacle));
        }
        list.Add(new SceneSolid("çember", new CapsuleShape(new Vec3(h.BoardX, 0, cz), new Vec3(h.Center.X + Hoop.RimRadiusM, 0, cz), 0.003),
            SolidRole.Obstacle));
    }

    // Kapı: duvarın iki yanı ve kapının üstü, kapı kanadı (o anki açısıyla), tutamak (kavranacak), menteşe, takoz,
    // müşteriler ve restoranın masası ile sandalyeleri.
    private static void AddDoor(LabSession s, List<SceneSolid> list)
    {
        DoorTask door = s.DoorTask;
        if (door == null)
            return;
        double y0 = SwingDoor.HingeY, y1 = y0 + DoorScene.WallThicknessM, hx = SwingDoor.HingeX, w = SwingDoor.WidthM;
        list.Add(new SceneSolid("duvar", OrientedBox.Aabb(DoorScene.WallMinX, y0, 0, hx, y1, DoorScene.WallHeightM), SolidRole.Obstacle));
        list.Add(new SceneSolid("duvar", OrientedBox.Aabb(hx + w, y0, 0, DoorScene.WallMaxX, y1, DoorScene.WallHeightM), SolidRole.Obstacle));
        list.Add(new SceneSolid("duvar", OrientedBox.Aabb(hx, y0, SwingDoor.HeightM, hx + w, y1, DoorScene.WallHeightM), SolidRole.Obstacle));
        AddLeaf(door.Door.AngleRad, list);
        list.Add(new SceneSolid("menteşe", DiscHullShape.Upright(new Vec3(hx, y0, 0), 0.003, SwingDoor.HeightM), SolidRole.Obstacle));
        Point3 stop = SwingDoor.EdgeAt(SwingDoor.OpenStopRad);
        list.Add(new SceneSolid("kapı takozu", DiscHullShape.Upright(Vec3.From(stop), 0.006, 0.015), SolidRole.Obstacle));
        for (int k = 0; k < door.Customers.Count; k++)
        {
            Vec3 feet = Vec3.From(door.Customers.PositionOf(k));
            list.Add(new SceneSolid("müşteri", DiscHullShape.Upright(feet, CustomerGroup.RadiusM, DoorScene.CustomerBodyHeightM), SolidRole.Obstacle));
            list.Add(new SceneSolid("müşteri", new SphereShape(feet + new Vec3(0, 0, DoorScene.CustomerBodyHeightM + DoorScene.CustomerHeadRadiusM),
                DoorScene.CustomerHeadRadiusM), SolidRole.Obstacle));
        }
        AddDining(list);
    }

    // Kapı kanadı (dışa doğru 5 mm kalın) ve tutamağı (dik çubuk ve kanada bağlayan iki ayak).
    private static void AddLeaf(double th, List<SceneSolid> list)
    {
        Vec3 hinge = new Vec3(SwingDoor.HingeX, SwingDoor.HingeY, 0);
        Vec3 u = new Vec3(Math.Cos(th), -Math.Sin(th), 0), n = new Vec3(Math.Sin(th), Math.Cos(th), 0), z = new Vec3(0, 0, 1);
        double w = SwingDoor.WidthM, t = DoorScene.PanelThicknessM, hgt = SwingDoor.HeightM;
        Vec3 center = hinge + u * (w / 2) + n * (t / 2) + z * (hgt / 2);
        list.Add(new SceneSolid("kapı kanadı", new OrientedBox(center, u, n, z, w / 2, t / 2, hgt / 2), SolidRole.Obstacle));
        Vec3 bar = Vec3.From(SwingDoor.HandleAt(th)), half = z * SwingDoor.HandleHalfLengthM;
        double r = DoorScene.HandleDiameterM / 2;
        list.Add(new SceneSolid("tutamak", new DiscHullShape(bar - half, r, bar + half, r), SolidRole.GraspTarget));
        for (int side = -1; side <= 1; side += 2)
        {
            Vec3 a = bar + half * (side * HandleLegFraction);
            list.Add(new SceneSolid("tutamak", new CapsuleShape(a, a + n * SwingDoor.HandleOffsetM, r), SolidRole.GraspTarget));
        }
    }

    // Restoranın masası (örtüsüyle) ve beş sandalye (oturak ve arkalık tek kutu).
    private static void AddDining(List<SceneSolid> list)
    {
        Point3 c = RestaurantLayout.TableCenter;
        double hx = RestaurantLayout.TableHalfX + 0.003, hy = RestaurantLayout.TableHalfY + 0.003;
        list.Add(new SceneSolid("restoran masası", OrientedBox.Aabb(c.X - hx, c.Y - hy, 0, c.X + hx, c.Y + hy, RestaurantLayout.TableHeightM),
            SolidRole.Obstacle));
        for (int k = 0; k < RestaurantLayout.SeatCount; k++)
        {
            Point3 p = RestaurantLayout.Seat(k);
            list.Add(new SceneSolid("sandalye", OrientedBox.Aabb(p.X - 0.015, p.Y - 0.015, 0, p.X + 0.015, p.Y + 0.015,
                RestaurantLayout.SeatHeightM + 0.04), SolidRole.Obstacle));
        }
    }
}
