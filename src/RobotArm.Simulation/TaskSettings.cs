#nullable enable
using System;
using System.Collections.Generic;
using RobotArm.Simulation.Contract;

namespace RobotArm.Simulation;

/// <summary>
/// Plan görevlerinin ayarları; yalnız taskKind ile seçilen kullanılır ve denetlenir. Varsayılanlar eski
/// ClosedLoopSettings ile aynıdır. Referans hareketlerin (taskKind 0–2) ayarı burada değil, reference alanındadır.
/// </summary>
public sealed record TaskSettings
{
    /// <summary>Çember.</summary>
    public CircleSettings Circle { get; init; } = new();

    /// <summary>A→B taşıma.</summary>
    public PickPlaceSettings PickPlace { get; init; } = new();

    /// <summary>Şekil ve yazı çizme.</summary>
    public DrawingSettings Drawing { get; init; } = new();

    /// <summary>Basket.</summary>
    public BasketballSettings Basketball { get; init; } = new();

    /// <summary>Kutuya bırakma.</summary>
    public BoxDropSettings BoxDrop { get; init; } = new();

    /// <summary>Engelden kaçınma.</summary>
    public ObstacleSettings Obstacle { get; init; } = new();

    /// <summary>Yığma.</summary>
    public StackSettings Stack { get; init; } = new();

    /// <summary>Reçel paketleme.</summary>
    public JamPackingSettings JamPacking { get; init; } = new();

    /// <summary>Restoran kapısı.</summary>
    public DoorSettings Door { get; init; } = new();

    /// <summary>Referans hareket mi (ayarı reference alanında).</summary>
    public static bool IsReference(TaskKind kind) =>
        kind is TaskKind.JointStep or TaskKind.JointQuintic or TaskKind.Cartesian;

    /// <summary>Web sürümünde uygulanıyor mu: bilinen her görev (4 Aralık'tan beri on ikisi de).</summary>
    public static bool IsAvailable(TaskKind kind) => Enum.IsDefined(kind);

    /// <summary>
    /// Seçilen plan görevinin kuralları (eski ClosedLoopValidator'ın sayı denetimleri ve formdaki kutuların sınırları);
    /// payloadKg, taşınan nesneyle birlikte sınırı aşmamalı. Erişim, kurulabilirlik, yazının uzunluğu ve harfleri,
    /// serbest çizimin boş olmaması çekirdeğin kuralıdır (CoreRules).
    /// </summary>
    public List<string> Problems(TaskKind kind, double payloadKg)
    {
        var problems = new List<string>();
        switch (kind)
        {
            case TaskKind.Circle:
                if (Present(problems, "circle", Circle)) CheckCircle(problems, Circle);
                break;
            case TaskKind.PickPlace:
                if (!Present(problems, "pickPlace", PickPlace)) break;
                Checks.Finite(problems, "taskSettings.pickPlace.blockStartXyM", PickPlace.BlockStartXyM, 2);
                Approach(problems, "pickPlace", PickPlace.ApproachS);
                Carried(problems, "taskSettings.pickPlace.blockMassKg", PickPlace.BlockMassKg, payloadKg, "blok");
                break;
            case TaskKind.Drawing:
                if (Present(problems, "drawing", Drawing)) CheckDrawing(problems, Drawing);
                break;
            case TaskKind.Basketball:
                if (!Present(problems, "basketball", Basketball)) break;
                Checks.InRange(problems, "taskSettings.basketball.hoopDistanceM", Basketball.HoopDistanceM, MinHoopDistanceM, MaxHoopDistanceM);
                Checks.InRange(problems, "taskSettings.basketball.hoopHeightM", Basketball.HoopHeightM, MinHoopHeightM, MaxHoopHeightM);
                Approach(problems, "basketball", Basketball.ApproachS);
                Carried(problems, "taskSettings.basketball.ballMassKg", Basketball.BallMassKg, payloadKg, "top");
                break;
            case TaskKind.BoxDrop:
                if (!Present(problems, "boxDrop", BoxDrop)) break;
                Checks.Finite(problems, "taskSettings.boxDrop.blockStartXyM", BoxDrop.BlockStartXyM, 2);
                Checks.InRange(problems, "taskSettings.boxDrop.pedestalM", BoxDrop.PedestalM, 0.0, MaxPropHeightM);
                Approach(problems, "boxDrop", BoxDrop.ApproachS);
                Carried(problems, "taskSettings.boxDrop.blockMassKg", BoxDrop.BlockMassKg, payloadKg, "blok");
                break;
            case TaskKind.Obstacle:
                if (!Present(problems, "obstacle", Obstacle)) break;
                Checks.InRange(problems, "taskSettings.obstacle.heightM", Obstacle.HeightM, 0.0, MaxPropHeightM);
                Approach(problems, "obstacle", Obstacle.ApproachS);
                Carried(problems, "taskSettings.obstacle.blockMassKg", Obstacle.BlockMassKg, payloadKg, "blok");
                break;
            case TaskKind.Stack:
                if (!Present(problems, "stack", Stack)) break;
                Approach(problems, "stack", Stack.ApproachS);
                Carried(problems, "taskSettings.stack.blockMassKg", Stack.BlockMassKg, payloadKg, "blok");
                break;
            case TaskKind.JamPacking:
                if (!Present(problems, "jamPacking", JamPacking)) break;
                Checks.InRange(problems, "taskSettings.jamPacking.beltSpeedMps", JamPacking.BeltSpeedMps, MinBeltSpeedMps, MaxBeltSpeedMps);
                Approach(problems, "jamPacking", JamPacking.ApproachS);
                Carried(problems, "taskSettings.jamPacking.jarMassKg", JamPacking.JarMassKg, payloadKg, "kavanoz");
                break;
            case TaskKind.Door:
                if (!Present(problems, "door", Door)) break;
                if (!double.IsFinite(Door.AutoPressS))
                    problems.Add("taskSettings.door.autoPressS: sonlu bir sayı olmalıdır (negatif: yalnız düğmeyle).");
                if (Door.CustomerCount < 1 || Door.CustomerCount > MaxCustomers)
                    problems.Add($"taskSettings.door.customerCount: 1 ile {MaxCustomers} arasında olmalıdır (şu an {Door.CustomerCount}).");
                Approach(problems, "door", Door.ApproachS);
                break;
        }
        return problems;
    }

    // Formdaki kutuların sınırları (ScenarioPanel) ve eski ClosedLoopValidator'ın sınırları.
    private const double MinHoopDistanceM = 0.25, MaxHoopDistanceM = 0.70;
    private const double MinHoopHeightM = 0.10, MaxHoopHeightM = 0.40;
    private const double MaxPropHeightM = 0.30;   // kaide ve engel
    private const double MinBeltSpeedMps = 0.005, MaxBeltSpeedMps = 0.1;
    private const int MaxCustomers = 5;            // eski CustomerGroup.MaxCount

    private static bool Present(List<string> problems, string field, object? settings)
    {
        if (settings is not null) return true;
        problems.Add($"taskSettings.{field}: boş olamaz.");
        return false;
    }

    private static void Approach(List<string> problems, string field, double approachS) =>
        Checks.PositiveFinite(problems, $"taskSettings.{field}.approachS", approachS);

    // Taşınan nesnenin kütlesi: negatif olamaz, yükle (payloadKg) toplamı sınırı aşamaz.
    private static void Carried(List<string> problems, string field, double massKg, double payloadKg, string what)
    {
        Checks.NotNegative(problems, field, massKg);
        if (double.IsFinite(massKg) && massKg >= 0.0 && double.IsFinite(payloadKg) && massKg + payloadKg > RobotArmLimits.MaxPayloadKg)
            problems.Add($"{field}: {what} ile yükün (payloadKg) toplamı en çok {Checks.Text(RobotArmLimits.MaxPayloadKg)} kg olabilir.");
    }

    private static void CheckCircle(List<string> problems, CircleSettings c)
    {
        Checks.Finite(problems, "taskSettings.circle.centerM", c.CenterM, 3);
        Checks.PositiveFinite(problems, "taskSettings.circle.radiusM", c.RadiusM);
        Checks.Known(problems, "taskSettings.circle.plane", c.Plane);
        Checks.PositiveFinite(problems, "taskSettings.circle.periodS", c.PeriodS);
        Approach(problems, "circle", c.ApproachS);
        Checks.NotNegative(problems, "taskSettings.circle.rampS", c.RampS);
        if (!double.IsFinite(c.PitchRad)) problems.Add("taskSettings.circle.pitchRad: sonlu bir sayı olmalıdır.");
    }

    private static void CheckDrawing(List<string> problems, DrawingSettings d)
    {
        Checks.Known(problems, "taskSettings.drawing.shape", d.Shape);
        if (d.Text is null) problems.Add("taskSettings.drawing.text: boş olamaz (null).");
        if (d.SketchXyM is null) problems.Add("taskSettings.drawing.sketchXyM: boş olamaz (null); çizgi yoksa [].");
        else
        {
            for (int k = 0; k < d.SketchXyM.Length; k++)
            {
                double[]? line = d.SketchXyM[k];
                if (line is null || line.Length % 2 != 0)
                    problems.Add($"taskSettings.drawing.sketchXyM[{k}]: ardışık x, y çiftleri olmalıdır.");
                else if (!Array.TrueForAll(line, double.IsFinite))
                    problems.Add($"taskSettings.drawing.sketchXyM[{k}]: sonlu sayılardan oluşmalıdır.");
            }
        }
        Approach(problems, "drawing", d.ApproachS);
    }
}

/// <summary>Çember izleme.</summary>
public sealed record CircleSettings
{
    /// <summary>Merkez (x, y, z), m.</summary>
    public double[] CenterM { get; init; } = [0.2, 0.0, 0.15];

    /// <summary>Yarıçap, m.</summary>
    public double RadiusM { get; init; } = 0.03;

    /// <summary>Düzlem.</summary>
    public CirclePlaneType Plane { get; init; } = CirclePlaneType.Vertical;

    /// <summary>Bir turun süresi, s.</summary>
    public double PeriodS { get; init; } = 4.0;

    /// <summary>Çembere yaklaşma süresi, s.</summary>
    public double ApproachS { get; init; } = 2.0;

    /// <summary>Açısal hızın yumuşak başlama süresi, s.</summary>
    public double RampS { get; init; } = 2.0;

    /// <summary>Takım eğimi, rad.</summary>
    public double PitchRad { get; init; }

    /// <summary>Dirsek dalı.</summary>
    public bool ElbowUp { get; init; } = true;
}

/// <summary>A→B taşıma.</summary>
public sealed record PickPlaceSettings
{
    /// <summary>Bloğun kütlesi, kg.</summary>
    public double BlockMassKg { get; init; } = 0.1;

    /// <summary>Bloğun başlangıç yeri (x, y), m; varsayılan A alanı: tabandan 17 cm, +40°.</summary>
    public double[] BlockStartXyM { get; init; } = SpotA();

    /// <summary>Başlangıç noktasına yaklaşma süresi, s.</summary>
    public double ApproachS { get; init; } = 2.0;

    internal static double[] SpotA() => [0.17 * Math.Cos(40.0 * Math.PI / 180.0), 0.17 * Math.Sin(40.0 * Math.PI / 180.0)];
}

/// <summary>Şekil ve yazı çizme.</summary>
public sealed record DrawingSettings
{
    /// <summary>Şekil.</summary>
    public DrawingShapeType Shape { get; init; } = DrawingShapeType.Star;

    /// <summary>Şekil yazı ise metin.</summary>
    public string Text { get; init; } = "KON445E";

    /// <summary>Serbest çizimin çizgileri; her çizgi ardışık x, y çiftleridir (taban çerçevesi), m.</summary>
    public double[][] SketchXyM { get; init; } = [];

    /// <summary>Başlangıç noktasına yaklaşma süresi, s.</summary>
    public double ApproachS { get; init; } = 2.0;
}

/// <summary>Basket atışı.</summary>
public sealed record BasketballSettings
{
    /// <summary>Potanın tabandan uzaklığı, m.</summary>
    public double HoopDistanceM { get; init; } = 0.40;

    /// <summary>Çemberin yüksekliği, m.</summary>
    public double HoopHeightM { get; init; } = 0.25;

    /// <summary>Topun kütlesi, kg.</summary>
    public double BallMassKg { get; init; } = 0.03;

    /// <summary>Başlangıç noktasına yaklaşma süresi, s.</summary>
    public double ApproachS { get; init; } = 2.0;
}

/// <summary>Kutuya bırakma.</summary>
public sealed record BoxDropSettings
{
    /// <summary>Bloğun kütlesi, kg.</summary>
    public double BlockMassKg { get; init; } = 0.1;

    /// <summary>Bloğun başlangıç yeri (x, y), m.</summary>
    public double[] BlockStartXyM { get; init; } = PickPlaceSettings.SpotA();

    /// <summary>Kutunun altındaki kaidenin yüksekliği, m.</summary>
    public double PedestalM { get; init; } = 0.06;

    /// <summary>Başlangıç noktasına yaklaşma süresi, s.</summary>
    public double ApproachS { get; init; } = 2.0;
}

/// <summary>Engelden kaçınma.</summary>
public sealed record ObstacleSettings
{
    /// <summary>Bloğun kütlesi, kg.</summary>
    public double BlockMassKg { get; init; } = 0.1;

    /// <summary>Engelin yüksekliği, m.</summary>
    public double HeightM { get; init; } = 0.10;

    /// <summary>Kaçınma açık mı.</summary>
    public bool Avoid { get; init; } = true;

    /// <summary>Başlangıç noktasına yaklaşma süresi, s.</summary>
    public double ApproachS { get; init; } = 2.0;
}

/// <summary>Blokları üst üste yığma.</summary>
public sealed record StackSettings
{
    /// <summary>Bir bloğun kütlesi, kg.</summary>
    public double BlockMassKg { get; init; } = 0.1;

    /// <summary>Başlangıç noktasına yaklaşma süresi, s.</summary>
    public double ApproachS { get; init; } = 2.0;
}

/// <summary>Reçel paketleme.</summary>
public sealed record JamPackingSettings
{
    /// <summary>Bir kavanozun kütlesi, kg.</summary>
    public double JarMassKg { get; init; } = 0.1;

    /// <summary>Bandın hızı, m/s.</summary>
    public double BeltSpeedMps { get; init; } = 0.04;

    /// <summary>Başlangıç noktasına yaklaşma süresi, s.</summary>
    public double ApproachS { get; init; } = 2.0;
}

/// <summary>Restoran kapısı.</summary>
public sealed record DoorSettings
{
    /// <summary>Zile kendiliğinden basılan an, s; negatifse yalnız düğmeyle.</summary>
    public double AutoPressS { get; init; } = 1.0;

    /// <summary>Müşteri sayısı (1–5).</summary>
    public int CustomerCount { get; init; } = 2;

    /// <summary>Başlangıç noktasına yaklaşma süresi, s.</summary>
    public double ApproachS { get; init; } = 2.0;
}
