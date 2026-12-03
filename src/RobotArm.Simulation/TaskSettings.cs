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

    /// <summary>Web sürümünde uygulanıyor mu. Bir görev eklenince yalnız burası ve denetimi değişir.</summary>
    public static bool IsAvailable(TaskKind kind) => IsReference(kind) || kind == TaskKind.PickPlace;

    /// <summary>Seçilen plan görevinin kuralları; payloadKg, taşınan nesneyle birlikte sınırı aşmamalı.</summary>
    public List<string> Problems(TaskKind kind, double payloadKg)
    {
        var problems = new List<string>();
        if (kind != TaskKind.PickPlace) return problems;
        if (PickPlace is null)
        {
            problems.Add("taskSettings.pickPlace: boş olamaz.");
            return problems;
        }
        Checks.Finite(problems, "taskSettings.pickPlace.blockStartXyM", PickPlace.BlockStartXyM, 2);
        Checks.PositiveFinite(problems, "taskSettings.pickPlace.approachS", PickPlace.ApproachS);
        double mass = PickPlace.BlockMassKg;
        Checks.NotNegative(problems, "taskSettings.pickPlace.blockMassKg", mass);
        if (double.IsFinite(mass) && mass >= 0.0 && double.IsFinite(payloadKg) && mass + payloadKg > RobotArmLimits.MaxPayloadKg)
            problems.Add($"taskSettings.pickPlace.blockMassKg: blok ile yükün (payloadKg) toplamı en çok {Checks.Text(RobotArmLimits.MaxPayloadKg)} kg olabilir.");
        return problems;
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
