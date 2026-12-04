#nullable enable
using System;
using System.Collections.Generic;
using RobotArm.Simulation.Collision;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;
using CoreTaskKind = RobotArm.Simulation.Session.TaskKind;

namespace RobotArm.Simulation;

// Motorun sahne yarısı: karedeki sahne nesneleri (sözleşme 2.4) ve o anki gerçek yük. Konumların hepsi eski çekirdekten
// gelir (LiveReadout, TaskGeometry, CollisionScene'in ölçüleri, görev planlarının sabitleri), WinForms 3B görünümünün
// okuduğu yerlerden; burada yalnız sözleşmenin biçimine (merkez, dönmemiş boyut, açı) çevrilir. Fizik hesabı yoktur.
// Sabit nesneler (alanlar, bant, koli, kutu, engel, pota, duvar, yol ve kılavuz çizgileri) koşunun başında bir kez
// kurulur ve her karede aynı dizilerle gider; diziler bir daha değiştirilmez.
public sealed partial class RobotArmEngine
{
    // Taşınan nesnenin, tutucuya göre takım eğiminden farkı: dik tutucuda (eğim π/2) nesne dik durur.
    private const double UprightToolPitchRad = Math.PI / 2.0;

    // Masadaki hedef alanlarının boyu, m (WinForms 3B sahnesindeki pedin boyu).
    private const double SpotSizeM = 0.06;

    // Kalem izinde iki nokta arasındaki en kısa uzaklık, m. Çekirdeğin mürekkebi 10 ms'de bir nokta tutar (≈ 0,5 mm);
    // her karede bütün iz gittiği için karede 2 mm'de bir nokta gönderilir. Çizginin ilk ve son noktası hep gider.
    private const double InkStepM = 0.002;

    private SceneObject[] _staticScene = [];

    // Referans hareketin o anki hedefi (RobotArmEngine.Decor.cs, BuildTarget); referans görevi değilse null.
    private SceneObject? _target;

    private CoreTaskKind? CurrentTask => _session.ClosedLoop ? _session.Closed.Task : null;

    // Görevin taşıdığı nesnenin kütlesi, kg (blok, kavanoz ya da top); nesne taşımayan görevde null.
    private double? CarriedMassKg => CurrentTask switch
    {
        CoreTaskKind.PickPlace or CoreTaskKind.BoxDrop or CoreTaskKind.Obstacle or CoreTaskKind.Stack or CoreTaskKind.JamPacking
            => _session.Closed.BlockMassKg,
        CoreTaskKind.Basketball => _session.Closed.BallMassKg,
        _ => null,
    };

    // O anki gerçek yük. Taşıma görevlerinde tesisin yükü kavrama anından sonraki ilk kontrolcü örneğinde değişir (ZOH);
    // karedeki "carried" ile tutarlı olsun diye o andaki değer verilir: temel yük + tutucudaysa nesne.
    private double PayloadNow(SimulationSample last, bool carried)
    {
        double? mass = CarriedMassKg;
        if (mass is null) return last.PayloadKg;
        return _session.Payload.MassKg + (carried ? mass.Value : 0.0);
    }

    // Koşunun başında: görevin hareket etmeyen nesneleri.
    private void BuildStaticScene()
    {
        var list = new List<SceneObject>();
        if (CurrentTask is CoreTaskKind task)
        {
            ClosedLoopSettings c = _session.Closed;
            AddSpots(list, c);
            AddPaths(list, c);
            switch (task)
            {
                case CoreTaskKind.BoxDrop:
                    AddDropBox(list, TaskGeometry.DropBox(c));
                    break;
                case CoreTaskKind.Obstacle:
                    Obstacle o = ObstaclePlan.Box(c.ObstacleHeightM);
                    list.Add(Box("obstacle", SceneObjectType.Obstacle, o.Min, o.Max, c.AvoidObstacle ? "kaçınma açık" : "kaçınma kapalı"));
                    break;
                case CoreTaskKind.Basketball:
                    AddHoop(list, TaskGeometry.Hoop(c));
                    break;
                case CoreTaskKind.JamPacking:
                    AddJamLine(list, c);
                    break;
                case CoreTaskKind.Door:
                    AddRestaurant(list);
                    break;
            }
        }
        _staticScene = list.ToArray();
        _target = BuildTarget();
    }

    // Her karede: sabit nesneler ve görevin hareketli nesneleri (blok, kule blokları, kavanozlar, top, file, kalem,
    // kalem izi, kapı, zil, müşteriler). Referans hareketlerde yalnız hedef; açık çevrimde boş.
    private SceneObject[] SceneObjects(LiveReadout r, bool carried, double[] q)
    {
        if (CurrentTask is not CoreTaskKind task) return [];
        var list = new List<SceneObject>(_staticScene);
        switch (task)
        {
            case CoreTaskKind.PickPlace:
            case CoreTaskKind.BoxDrop:
            case CoreTaskKind.Obstacle:
                AddBlock(list, r, carried, q);
                break;
            case CoreTaskKind.Stack:
                AddStack(list);
                break;
            case CoreTaskKind.JamPacking:
                AddJars(list, r, q);
                break;
            case CoreTaskKind.Basketball:
                AddBall(list, r);
                break;
            case CoreTaskKind.Drawing:
                AddPen(list, r, q);
                AddInk(list);
                break;
            case CoreTaskKind.Door:
                AddDoor(list, r);
                break;
        }
        if (_target is not null) list.Add(_target);
        return list.ToArray();
    }

    // ---------------- Sabit nesneler ----------------

    // Masadaki alanlar: A→B taşımada ve engelde A, B; kutuda A; kulede 1, 2, 3 ve K (kule).
    private static void AddSpots(List<SceneObject> list, ClosedLoopSettings c)
    {
        Point3[] spots = TaskGeometry.Spots(c);
        string[] names = TaskGeometry.SpotNames(c);
        for (int k = 0; k < spots.Length; k++)
        {
            Point3 p = spots[k];
            double yaw = Math.Atan2(p.Y, p.X);
            list.Add(new SceneObject("spot" + names[k], SceneObjectType.Spot, [p.X, p.Y, 0.0], yaw, 0.0,
                [SpotSizeM, SpotSizeM, 0.0], false, "", null, Turn(yaw, 0.0)));
        }
    }

    // İzlenecek yol (çember, kapı tutamağının yayı) ve çizimde kâğıttaki kılavuz çizgileri (WinForms'ta soluk çizilen).
    private void AddPaths(List<SceneObject> list, ClosedLoopSettings c)
    {
        List<Point3> path = TaskGeometry.Path(c, _session.Parameters);
        if (path.Count > 1)
            list.Add(Line(c.Task == CoreTaskKind.Circle ? "circlePath" : "doorPath", SceneObjectType.Path, path,
                c.Task == CoreTaskKind.Circle ? "çember yolu" : "tutamağın yayı"));
        List<List<Point3>> guides = TaskGeometry.Guides(c);
        for (int k = 0; k < guides.Count; k++)
            if (guides[k].Count > 0) list.Add(Line("guide" + (k + 1), SceneObjectType.Path, guides[k], "kılavuz"));
    }

    // Kutu (ağzı açık, cam duvarlı) ve altındaki kaide; ölçüler CollisionScene.AddDropBox ile aynı.
    private static void AddDropBox(List<SceneObject> list, DropBox box)
    {
        double cx = box.Center.X, cy = box.Center.Y, o = box.OuterHalfM, p = box.PedestalHeightM;
        list.Add(Box("box", SceneObjectType.Box, new Point3(cx - o, cy - o, p), new Point3(cx + o, cy + o, box.RimZ), "kutu") with
        {
            DimsM = Dims(("wallM", DropBox.WallM), ("floorM", DropBox.BottomM)),
        });
        if (p > 0.0)
            list.Add(Box("pedestal", SceneObjectType.Pedestal, new Point3(cx - o - 0.005, cy - o - 0.005, 0.0),
                new Point3(cx + o + 0.005, cy + o + 0.005, p), "kaide"));
    }

    // Pota: çember (halka), pano ve direk (CollisionScene.AddHoop'un ölçüleri). File her karede ayrıca gelir.
    private static void AddHoop(List<SceneObject> list, Hoop h)
    {
        double ring = 2.0 * (Hoop.RimRadiusM + Hoop.RimTubeM);
        list.Add(new SceneObject("hoop", SceneObjectType.Hoop, Xyz(h.Center), 0.0, 0.0, [ring, ring, 2.0 * Hoop.RimTubeM], false,
            "çember", null, null, Dims(("rimRadiusM", Hoop.RimRadiusM), ("tubeRadiusM", Hoop.RimTubeM))));
        list.Add(Box("hoopBoard", SceneObjectType.Obstacle, new Point3(h.BoardX, -Hoop.BoardHalfWidthM, h.BoardBottomZ),
            new Point3(h.BoardX + 0.01, Hoop.BoardHalfWidthM, h.BoardTopZ), "pano"));
        double r = Hoop.PoleRadiusM, top = h.BoardTopZ - 0.02;
        list.Add(Box("hoopPole", SceneObjectType.Obstacle, new Point3(h.PoleX - r, -r, 0.0), new Point3(h.PoleX + r, r, top),
            "pota direği"));
    }

    // Reçel hattı: bant, dolum makinesi ve koli (CollisionScene.AddJamLine'ın ölçüleri; bant çizimdeki gibi makinenin
    // 4 cm ötesinden bandın sonuna dek).
    private static void AddJamLine(List<SceneObject> list, ClosedLoopSettings c)
    {
        double x = ConveyorTask.BeltX, y0 = CollisionScene.BeltStartY(), y1 = ConveyorTask.EndY, h = ConveyorTask.BeltHalfWidthM;
        list.Add(Box("belt", SceneObjectType.Belt, new Point3(x - h, y1, 0.0), new Point3(x + h, y0, ConveyorTask.BeltTopM),
            "−y yönünde " + Math.Round(c.BeltSpeedMps * 1000.0).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " mm/s") with
        {
            DimsM = Dims(("railWidthM", ConveyorTask.RailWidthM), ("railHeightM", ConveyorTask.RailHeightM),
                ("railGapM", ConveyorTask.RailGapM), ("rollerRadiusM", ConveyorTask.RollerRadiusM), ("rollerZM", ConveyorTask.RollerZM)),
        });
        double fy = JamPackingTask.FillerY + 0.05;
        list.Add(Box("filler", SceneObjectType.Obstacle, new Point3(x - 0.055, fy - 0.05, 0.0), new Point3(x + 0.055, fy + 0.05, 0.10),
            "dolum makinesi"));
        Point3 crate = JamPackingTask.CrateCenter();
        double side = 2.0 * JamPackingTask.CellPitchM;
        list.Add(new SceneObject("crate", SceneObjectType.Crate, [crate.X, crate.Y, JamPackingTask.CrateWallM / 2.0],
            JamPackingTask.CrateAngleRad, 0.0, [side, side, JamPackingTask.CrateWallM], false, "koli (2×2)", null,
            Turn(JamPackingTask.CrateAngleRad, 0.0),
            Dims(("boardM", JamPackingTask.CrateBoardM), ("floorM", JamPackingTask.CrateFloorM),
                ("dividerHeightM", JamPackingTask.DividerFraction * JamPackingTask.CrateWallM))));
    }

    // Kapı görevinin sabitleri: vitrin duvarı (kapının iki yanı ve üstü), restoranın masası ve sandalyeleri.
    private static void AddRestaurant(List<SceneObject> list)
    {
        double y0 = SwingDoor.HingeY, y1 = y0 + DoorScene.WallThicknessM, hx = SwingDoor.HingeX, w = SwingDoor.WidthM;
        list.Add(Box("wallLeft", SceneObjectType.Obstacle, new Point3(DoorScene.WallMinX, y0, 0.0), new Point3(hx, y1, DoorScene.WallHeightM), "duvar"));
        list.Add(Box("wallRight", SceneObjectType.Obstacle, new Point3(hx + w, y0, 0.0), new Point3(DoorScene.WallMaxX, y1, DoorScene.WallHeightM), "duvar"));
        list.Add(Box("wallTop", SceneObjectType.Obstacle, new Point3(hx, y0, SwingDoor.HeightM), new Point3(hx + w, y1, DoorScene.WallHeightM), "duvar"));
        Point3 t = RestaurantLayout.TableCenter;
        double tx = RestaurantLayout.TableHalfX + 0.003, ty = RestaurantLayout.TableHalfY + 0.003;
        list.Add(Box("diningTable", SceneObjectType.Obstacle, new Point3(t.X - tx, t.Y - ty, 0.0),
            new Point3(t.X + tx, t.Y + ty, RestaurantLayout.TableHeightM), "restoran masası"));
        for (int k = 0; k < RestaurantLayout.SeatCount; k++)
        {
            Point3 p = RestaurantLayout.Seat(k);
            double facing = RestaurantLayout.SeatFacingRad(k); // yerel +x masaya bakar; arkalık −x yanında
            list.Add(Box("chair" + (k + 1), SceneObjectType.Obstacle, new Point3(p.X - 0.015, p.Y - 0.015, 0.0),
                new Point3(p.X + 0.015, p.Y + 0.015, RestaurantLayout.SeatHeightM + 0.04), "sandalye") with
            {
                YawRad = facing,
                Rotation = Turn(facing, 0.0),
                DimsM = Dims(("seatHeightM", RestaurantLayout.SeatHeightM)),
            });
        }
    }

    // ---------------- Hareketli nesneler ----------------

    // Tek blok (A→B taşıma, engel, kutu): taşınırken tutucuyla eğilir; kutuya düşen blok eksenlere hizalıdır.
    private void AddBlock(List<SceneObject> list, LiveReadout r, bool carried, double[] q)
    {
        if (r.BlockCenter is null) return;
        double size = PickPlacePlan.BlockSizeM;
        bool dropped = _session.Dropped is { Released: true };
        double yaw = dropped ? 0.0 : r.BlockYawRad;
        double pitch = carried ? ForwardKinematics.ToolPitch(q) - UprightToolPitchRad : 0.0;
        list.Add(new SceneObject("block1", SceneObjectType.Block, Xyz(r.BlockCenter), yaw, pitch, [size, size, size], carried,
            r.BlockText, null, Turn(yaw, pitch)));
    }

    // Kule görevinin üç bloğu (StackState): tutucuda, kulede, masada ya da devrilmiş. Yön StackState'in gerçek yönüdür:
    // tutucudaki blok kavrama anındaki göreli yönünü korur (R = R_takım·R_göreli), bırakılan blok yaw'ını korur. yawRad ve
    // pitchRad bu yönden okunur (yaw = atan2(R10, R00), pitch = asin(−R20)); çizim için rotation esastır.
    private void AddStack(List<SceneObject> list)
    {
        StackState? stack = _session.Stack;
        if (stack is null) return;
        double size = PickPlacePlan.BlockSizeM;
        for (int k = 0; k < stack.Centers.Length; k++)
        {
            Point3 c = stack.Centers[k];
            if (c is null) continue;
            double[] r = stack.Rotations[k];
            double yaw = Math.Atan2(r[3], r[0]), pitch = Math.Asin(Math.Clamp(-r[6], -1.0, 1.0));
            double[][]? rotation = r[0] == 1.0 && r[4] == 1.0 && r[8] == 1.0 ? null : [[r[0], r[1], r[2]], [r[3], r[4], r[5]], [r[6], r[7], r[8]]];
            list.Add(new SceneObject("block" + (k + 1), SceneObjectType.Block, Xyz(c), yaw, pitch, [size, size, size],
                k == stack.CarriedBlock, stack.StateOf(k), null, rotation));
        }
    }

    /// <summary>Yığma görevinin karedeki bilgisi (kayıklıklar, açı farkları); başka görevde null.</summary>
    private StackInfo? StackInfoNow()
    {
        StackState? stack = _session.Stack;
        if (stack is null) return null;
        double max = stack.MaxOffsetM;
        return new StackInfo(stack.Stacked, stack.ToppledBlock > 0 ? stack.ToppledBlock : null, stack.OffsetsM, stack.YawDiffsRad,
            double.IsNaN(max) ? null : max);
    }

    // Reçel kavanozları: dolum makinesindekiler listede yoktur; tutucudaki kavanoz kapağından, takım ekseni boyunca asılıdır.
    private void AddJars(List<SceneObject> list, LiveReadout r, double[] q)
    {
        JamLine? jam = _session.Jam;
        if (jam is null || r.Jars is null) return;
        double t = _session.TimeS, h = JamPackingTask.JarHeightM, d = 2.0 * JamPackingTask.JarRadiusM;
        Frame3 tool = _session.CurrentLinkFrames()[4];
        for (int k = 0; k < r.Jars.Length; k++)
        {
            Point3 bottom = r.Jars[k];
            if (bottom is null) continue;
            bool held = jam.Catch(k).CarryingAt(t);
            Point3 center = held ? tool.Apply(ConveyorTask.GraspZM - h / 2.0, 0.0, 0.0) : new Point3(bottom.X, bottom.Y, bottom.Z + h / 2.0);
            double yaw = held ? q[0] : 0.0, pitch = held ? ForwardKinematics.ToolPitch(q) - UprightToolPitchRad : 0.0;
            list.Add(new SceneObject("jar" + (k + 1), SceneObjectType.Jar, Xyz(center), yaw, pitch, [d, d, h], held,
                jam.Catch(k).BlockPlaceAt(t), null, Turn(yaw, pitch)));
        }
        // Koli sabittir ama durumu değişir: sabit listedeki koliyi o anki sayıyla yenisiyle değiştir.
        int crate = list.FindIndex(o => o.Id == "crate");
        if (crate >= 0) list[crate] = list[crate] with { StateText = jam.Describe(t) };
    }

    // Basket topu ve filenin o anki şekli.
    private void AddBall(List<SceneObject> list, LiveReadout r)
    {
        BasketBall? ball = _session.Ball;
        if (ball is null || r.BallCenter is null) return;
        double d = 2.0 * BasketBall.RadiusM;
        list.Add(new SceneObject("ball", SceneObjectType.Ball, Xyz(r.BallCenter), 0.0, 0.0, [d, d, d], !r.BallReleased,
            ball.Describe(), null));
        if (r.NetLines is { Count: > 1 })
            list.Add(Line("net", SceneObjectType.Net, r.NetLines, ball.Net.Touching ? "top filede" : "file"));
    }

    // Kalem: takım ekseni boyunca, ucu parmak uçlarının önünde, kuyruğu takım noktasının arkasında (LiveReadout.PenTip/PenTail).
    private void AddPen(List<SceneObject> list, LiveReadout r, double[] q)
    {
        if (r.PenTip is null || r.PenTail is null) return;
        double length = DrawingPlan.PenTipBeyondToolM + DrawingPlan.PenTailBehindToolM, d = 2.0 * CollisionScene.PenRadiusM;
        var mid = new Point3((r.PenTip.X + r.PenTail.X) / 2.0, (r.PenTip.Y + r.PenTail.Y) / 2.0, (r.PenTip.Z + r.PenTail.Z) / 2.0);
        bool down = _session.TaskStatus is { } status && status.DrawingAt(_session.TimeS);
        double pitch = ForwardKinematics.ToolPitch(q);
        list.Add(new SceneObject("pen", SceneObjectType.Pen, Xyz(mid), q[0], pitch, [length, d, d], true,
            down ? "kâğıtta" : "havada", null, Turn(q[0], pitch)));
    }

    // Kalem izi: her kalem inişi bir çizgi (ToolTrail.Ink), 2 mm'de bir nokta.
    private void AddInk(List<SceneObject> list)
    {
        for (int k = 0; k < _trail.Ink.Count; k++)
        {
            List<Point3> stroke = Thin(_trail.Ink[k], InkStepM);
            if (stroke.Count > 0) list.Add(Line("ink" + (k + 1), SceneObjectType.Ink, stroke, "mürekkep"));
        }
    }

    // Kapı kanadı (yawRad = kapının açısı), zil düğmesi ve müşteriler.
    private void AddDoor(List<SceneObject> list, LiveReadout r)
    {
        DoorTask? door = _session.DoorTask;
        if (door is null) return;
        double th = r.DoorAngleRad, w = SwingDoor.WidthM, t = DoorScene.PanelThicknessM, hgt = SwingDoor.HeightM;
        // Kanadın ortası: menteşe + u·w/2 + n·t/2 + z·h/2; u = (cos θ, −sin θ), n = (sin θ, cos θ) (CollisionScene.AddLeaf).
        double cx = SwingDoor.HingeX + Math.Cos(th) * w / 2.0 + Math.Sin(th) * t / 2.0;
        double cy = SwingDoor.HingeY - Math.Sin(th) * w / 2.0 + Math.Cos(th) * t / 2.0;
        list.Add(new SceneObject("door", SceneObjectType.Door, [cx, cy, hgt / 2.0], th, 0.0, [w, t, hgt], false, door.DescribeScene(), null,
            Turn(-th, 0.0), DoorDims));
        double b = 2.0 * DoorScene.ButtonRadiusM;
        list.Add(new SceneObject("bell", SceneObjectType.Bell, [DoorScene.ButtonX, DoorScene.ButtonY, DoorScene.ButtonZ], 0.0, 0.0,
            [b, 0.003, b], false, r.ButtonLit ? "yanıyor" : "sönük", null));
        double height = DoorScene.CustomerBodyHeightM + 2.0 * DoorScene.CustomerHeadRadiusM, d = 2.0 * CustomerGroup.RadiusM;
        for (int k = 0; k < r.Customers.Length; k++)
        {
            Point3 feet = r.Customers[k];
            string state = r.CustomerSeated[k] ? "oturdu" : door.Customers.StateOf(k) switch
            {
                CustomerState.Waiting => "kapıda bekliyor",
                CustomerState.Walking => "kapıdan geçiyor",
                _ => "içeride",
            };
            double heading = r.CustomerHeadingRad[k]; // yerel +x yüzün baktığı yön
            list.Add(new SceneObject("customer" + (k + 1), SceneObjectType.Customer, [feet.X, feet.Y, feet.Z + height / 2.0],
                heading, 0.0, [d, d, height], false, state, null, Turn(heading, 0.0), CustomerDims));
        }
    }

    // ---------------- Yardımcılar ----------------

    // Kapı tutamağı, kanadın yerel çerçevesinde (orijin menteşenin dibi, x kanat boyunca, −y kola bakan iç yüz, z yukarı):
    // çubuğun ortası (handleXM, handleYM, handleZM), düşey çubuğun yarı boyu ve çapı (WinForms DoorProps3D.Leaf, SwingDoor).
    private static readonly IReadOnlyDictionary<string, double> DoorDims = Dims(
        ("handleXM", SwingDoor.HandleRadiusM), ("handleYM", -SwingDoor.HandleOffsetM), ("handleZM", SwingDoor.HandleZM),
        ("handleHalfLengthM", SwingDoor.HandleHalfLengthM), ("handleDiameterM", DoorScene.HandleDiameterM));

    // Müşterinin başının yarıçapı (boy sizeM[2], baş dahil; WinForms Human3D).
    private static readonly IReadOnlyDictionary<string, double> CustomerDims = Dims(("headRadiusM", DoorScene.CustomerHeadRadiusM));

    // Nesneye özgü ölçüler (sözleşme 2.4, dimsM). Anahtarlar sözleşmedeki gibi camelCase yazılır.
    private static IReadOnlyDictionary<string, double> Dims(params (string Key, double Value)[] entries)
    {
        var dims = new Dictionary<string, double>(entries.Length);
        foreach ((string key, double value) in entries) dims.Add(key, value);
        return dims;
    }

    /// <summary>
    /// R = Rz(yaw)·Ry(pitch), satır satır (LinkFrames'teki çerçevelerle aynı tanım: Ry pozitif açıyla x eksenini aşağı
    /// yatırır). İkisi de 0 ise null (eksenlere hizalı).
    /// </summary>
    internal static double[][]? Turn(double yaw, double pitch)
    {
        if (yaw == 0.0 && pitch == 0.0) return null;
        double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch);
        return [[cy * cp, -sy, cy * sp], [sy * cp, cy, sy * sp], [-sp, 0.0, cp]];
    }

    // Eksenlere hizalı kutu: köşelerinden merkez ve boyut.
    private static SceneObject Box(string id, SceneObjectType type, Point3 min, Point3 max, string state) =>
        new(id, type, [(min.X + max.X) / 2.0, (min.Y + max.Y) / 2.0, (min.Z + max.Z) / 2.0], 0.0, 0.0,
            [max.X - min.X, max.Y - min.Y, max.Z - min.Z], false, state, null);

    // Çizgi türündeki nesne: noktalar pointsM'de, merkez ve boyut noktaları çevreleyen kutudan.
    private static SceneObject Line(string id, SceneObjectType type, List<Point3> points, string state)
    {
        double[] lo = [double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity];
        double[] hi = [double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity];
        var pts = new double[points.Count][];
        for (int k = 0; k < points.Count; k++)
        {
            pts[k] = Xyz(points[k]);
            for (int i = 0; i < 3; i++)
            {
                lo[i] = Math.Min(lo[i], pts[k][i]);
                hi[i] = Math.Max(hi[i], pts[k][i]);
            }
        }
        return new SceneObject(id, type, [(lo[0] + hi[0]) / 2.0, (lo[1] + hi[1]) / 2.0, (lo[2] + hi[2]) / 2.0], 0.0, 0.0,
            [hi[0] - lo[0], hi[1] - lo[1], hi[2] - lo[2]], false, state, pts);
    }

    /// <summary>Çizgiyi seyreltir: ilk nokta, bir öncekinden en az step uzaktaki noktalar ve son nokta.</summary>
    internal static List<Point3> Thin(List<Point3> line, double step)
    {
        var kept = new List<Point3>();
        for (int k = 0; k < line.Count; k++)
        {
            Point3 p = line[k];
            if (kept.Count > 0 && k < line.Count - 1)
            {
                Point3 a = kept[^1];
                double dx = p.X - a.X, dy = p.Y - a.Y, dz = p.Z - a.Z;
                if (dx * dx + dy * dy + dz * dz < step * step) continue;
            }
            kept.Add(p);
        }
        return kept;
    }
}
