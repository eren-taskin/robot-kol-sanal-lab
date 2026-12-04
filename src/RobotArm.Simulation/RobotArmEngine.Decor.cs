#nullable enable
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;
using CoreTaskKind = RobotArm.Simulation.Session.TaskKind;

namespace RobotArm.Simulation;

// Koşunun başında bir kez giden sabit nesneler (RunInfo.staticObjects; sözleşme 2.6): masa, çizim kâğıdı ve kapı
// görevinde restoranın zemini ile süsleri. Referans hareketin hedefi (BuildTarget) 4 Aralık'tan beri karelerde gider. Bunlar karelerde gitmez; karelerdeki nesnelerle kimlik
// çakışmaz. Ölçüler WinForms 3B sınıflarındandır (ArmScene3D, DoorProps3D, Restaurant3D); fiziğe girmezler. Ölçüsü
// çekirdekte olanlar çekirdekten (DrawingPlan, SwingDoor, DoorScene, RestaurantLayout, CustomerGroup) okunur.
public sealed partial class RobotArmEngine
{
    // Laboratuvar masası (ArmScene3D.CreateTable): 110 cm × 100 cm, 2 cm kalın, üst yüzü z = 0, ortası x = 0,2 m.
    private const double TableCenterXM = 0.2, TableLengthXM = 1.1, TableWidthYM = 1.0, TableThicknessM = 0.02;

    // Çizim kâğıdı (ArmScene3D): x boyunca 14 cm, y boyunca 26 cm, ortası DrawingPlan.CenterXM.
    private const double PaperLengthXM = 0.14, PaperWidthYM = 0.26;

    // Referans hareketin hedef küresinin çapı (ArmScene3D: yarıçap 7 mm).
    private const double TargetDiameterM = 0.014;

    // Restoranın süsleri (DoorProps3D.Decor, DoorProps3D.Parts, Restaurant3D): yalnız çizim ölçüleri.
    private const double MatDepthM = 0.06, MatMarginM = 0.01, MatThicknessM = 0.002;
    private const double RunnerWidthM = 0.05, RunnerThicknessM = 0.0008;
    private const double HingeDiameterM = 0.006, StopDiameterM = 0.012, StopHeightM = 0.015;
    private const double FloorMarginM = 0.04, FloorThicknessM = 0.0006, SidewalkDepthM = 0.20;
    private const double SignAboveM = 0.014;

    private SceneObject[] BuildStaticObjects()
    {
        var list = new List<SceneObject>
        {
            Fixed("table", SceneObjectType.Table, [TableCenterXM, 0.0, -TableThicknessM / 2.0],
                [TableLengthXM, TableWidthYM, TableThicknessM], "masa"),
        };
        if (CurrentTask is not CoreTaskKind task) return list.ToArray();
        ClosedLoopSettings c = _session.Closed;
        if (task == CoreTaskKind.Drawing)
            list.Add(Fixed("paper", SceneObjectType.Paper, [DrawingPlan.CenterXM, 0.0, 0.0], [PaperLengthXM, PaperWidthYM, 0.0], "kâğıt"));
        if (task == CoreTaskKind.Door) AddRestaurantDecor(list);
        return list.ToArray();
    }

    // Referans hareketin hedefi (taskKind 0–2): Kartezyen hedefte gönderilen nokta, eklem hedefinde hedef açılarda takımın
    // yeri (ileri kinematik sunucuda, TaskGeometry.Path). Sabit listede değil, karelerde gider: canlı SetReference hedefi
    // değiştirir ve sayfa eklem hedefinin yerini hesaplayamaz (WEB.S.5). Koşu başında ve her kabul edilen canlı hedeften
    // sonra yeniden kurulur. Başka görevde null.
    private SceneObject? BuildTarget()
    {
        if (CurrentTask is null) return null;
        List<Point3> path = TaskGeometry.Path(_session.Closed, _session.Parameters);
        return path.Count == 1
            ? Fixed("target", SceneObjectType.Target, Xyz(path[0]), [TargetDiameterM, TargetDiameterM, TargetDiameterM], "hedef")
            : null;
    }

    // Kapı görevi: içerideki ahşap zemin, dışarıdaki kaldırım, paspas, içerideki yürüme şeridi, menteşe, takoz, tabela.
    private static void AddRestaurantDecor(List<SceneObject> list)
    {
        double hx = SwingDoor.HingeX, hy = SwingDoor.HingeY, w = SwingDoor.WidthM, face = hy + DoorScene.WallThicknessM;
        double cx = hx + w / 2.0;
        Point3 t = RestaurantLayout.TableCenter;
        double x0 = hx - FloorMarginM, x1 = t.X + RestaurantLayout.TableHalfX + 2.0 * FloorMarginM;
        double y0 = t.Y - RestaurantLayout.TableHalfY - 3.0 * FloorMarginM;
        list.Add(Fixed("restaurantFloor", SceneObjectType.Decor, [(x0 + x1) / 2.0, (y0 + hy) / 2.0, FloorThicknessM / 2.0],
            [x1 - x0, hy - y0, FloorThicknessM], "ahşap zemin"));
        list.Add(Fixed("sidewalk", SceneObjectType.Decor,
            [(DoorScene.WallMinX + DoorScene.WallMaxX) / 2.0, face + SidewalkDepthM / 2.0, FloorThicknessM / 2.0],
            [DoorScene.WallMaxX - DoorScene.WallMinX, SidewalkDepthM, FloorThicknessM], "kaldırım"));
        list.Add(Fixed("doorMat", SceneObjectType.Decor, [cx, face + MatDepthM / 2.0, MatThicknessM / 2.0],
            [w + 2.0 * MatMarginM, MatDepthM, MatThicknessM], "paspas"));
        double y1 = CustomerGroup.EndY;
        list.Add(Fixed("runner", SceneObjectType.Decor, [CustomerGroup.PathX, (hy + y1) / 2.0, RunnerThicknessM / 2.0],
            [RunnerWidthM, hy - y1, RunnerThicknessM], "yürüme şeridi"));
        list.Add(Fixed("doorHinge", SceneObjectType.Decor, [hx, hy, SwingDoor.HeightM / 2.0],
            [HingeDiameterM, HingeDiameterM, SwingDoor.HeightM], "menteşe"));
        Point3 stop = SwingDoor.EdgeAt(SwingDoor.OpenStopRad);
        list.Add(Fixed("doorStop", SceneObjectType.Decor, [stop.X, stop.Y, StopHeightM / 2.0],
            [StopDiameterM, StopDiameterM, StopHeightM], "takoz"));
        list.Add(Fixed("sign", SceneObjectType.Decor, [cx, hy, DoorScene.WallHeightM + SignAboveM], [0.0, 0.0, 0.0], "RESTORAN"));
    }

    private static SceneObject Fixed(string id, SceneObjectType type, double[] posM, double[] sizeM, string state) =>
        new(id, type, posM, 0.0, 0.0, sizeM, false, state, null);
}
