using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Bir deney dosyasının içeriği: oturumun bütün ayarları (kol, ortam, yük, çözücü, girişler, başlangıç durumu,
/// kapalı çevrim ayarları, süre, hız). Simülasyon geçmişi kaydedilmez; dosya açılınca koşu baştan yapılır.
/// </summary>
public class ScenarioData
{
    /// <summary>Dosya biçiminin sürümü.</summary>
    public int Version { get; set; } = 1;

    /// <summary>Kol parametreleri.</summary>
    public ArmParameters Parameters { get; set; }

    /// <summary>Ortamın adı.</summary>
    public string EnvironmentName { get; set; }

    /// <summary>Yerçekimi ivmesi, m/s².</summary>
    public double GravityMps2 { get; set; }

    /// <summary>Uçtaki yük, kg.</summary>
    public double PayloadKg { get; set; }

    /// <summary>Çözücü.</summary>
    public SolverKind Solver { get; set; }

    /// <summary>Adım boyu h, s.</summary>
    public double StepSizeS { get; set; }

    /// <summary>Dormand–Prince toleransları.</summary>
    public double RelativeTolerance { get; set; }

    /// <summary>Dormand–Prince mutlak toleransı.</summary>
    public double AbsoluteTolerance { get; set; }

    /// <summary>Giriş türü.</summary>
    public InputMode Mode { get; set; }

    /// <summary>Eklem girişleri.</summary>
    public JointInput[] Inputs { get; set; }

    /// <summary>Başlangıç açıları, rad.</summary>
    public double[] InitialQRad { get; set; }

    /// <summary>Başlangıç hızları, rad/s.</summary>
    public double[] InitialQdRadPerS { get; set; }

    /// <summary>Kapalı çevrim mi.</summary>
    public bool ClosedLoop { get; set; }

    /// <summary>Kapalı çevrim ayarları (kontrolcü, kazançlar, görev, serbest çizim ...).</summary>
    public ClosedLoopSettings Closed { get; set; }

    /// <summary>Koşu süresi, s.</summary>
    public double DurationS { get; set; }

    /// <summary>Oynatma hızı.</summary>
    public double SpeedFactor { get; set; }
}

/// <summary>
/// Deney dosyası (JSON): oturumun ayarlarını yazar ve okur. Sayılar her zaman nokta ondalıklı yazılır (dile bağlı
/// değildir); seçenekler ("ComputedTorque", "BoxDrop" ...) adlarıyla yazılır, böylece dosya elle de okunabilir.
/// </summary>
public static class ScenarioFile
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    /// <summary>Oturumun ayarlarını JSON olarak yazar.</summary>
    public static void Save(LabSession s, TextWriter writer)
    {
        ScenarioData d = new ScenarioData();
        d.Parameters = s.Parameters;
        d.EnvironmentName = s.Environment.Name;
        d.GravityMps2 = s.Environment.GravityMps2;
        d.PayloadKg = s.Payload.MassKg;
        d.Solver = s.Solver;
        d.StepSizeS = s.StepSizeS;
        d.RelativeTolerance = s.RelativeTolerance;
        d.AbsoluteTolerance = s.AbsoluteTolerance;
        d.Mode = s.Mode;
        d.Inputs = s.Inputs;
        d.InitialQRad = s.InitialQRad;
        d.InitialQdRadPerS = s.InitialQdRadPerS;
        d.ClosedLoop = s.ClosedLoop;
        d.Closed = s.Closed;
        d.DurationS = s.DurationS;
        d.SpeedFactor = s.SpeedFactor;
        writer.Write(JsonSerializer.Serialize(d, Options));
    }

    /// <summary>
    /// JSON'u okur ve ayarları oturuma yazar (geçmiş değişmez; ardından Sıfırla gerekir). Dosya bozuksa oturuma
    /// dokunmaz ve Türkçe nedeni döndürür; sorun yoksa boş metin.
    /// </summary>
    public static string Load(TextReader reader, LabSession s)
    {
        ScenarioData d;
        try
        {
            d = JsonSerializer.Deserialize<ScenarioData>(reader.ReadToEnd(), Options);
        }
        catch (JsonException ex)
        {
            return "Deney dosyası okunamadı: " + ex.Message;
        }
        if (d == null || d.Parameters == null || d.Closed == null || d.Inputs == null || d.Inputs.Length != 4)
            return "Deney dosyası eksik: kol parametreleri, girişler veya kapalı çevrim ayarları yok.";
        Apply(d, s);
        return "";
    }

    private static void Apply(ScenarioData d, LabSession s)
    {
        s.Parameters = d.Parameters;
        s.Environment = new GravityEnvironment(d.EnvironmentName ?? "Özel", d.GravityMps2);
        s.Payload = new Payload(d.PayloadKg);
        s.Solver = d.Solver;
        s.StepSizeS = d.StepSizeS;
        s.RelativeTolerance = d.RelativeTolerance;
        s.AbsoluteTolerance = d.AbsoluteTolerance;
        s.Mode = d.Mode;
        s.Inputs = d.Inputs;
        s.InitialQRad = d.InitialQRad;
        s.InitialQdRadPerS = d.InitialQdRadPerS;
        s.ClosedLoop = d.ClosedLoop;
        s.Closed = d.Closed;
        s.DurationS = d.DurationS;
        s.SpeedFactor = d.SpeedFactor;
    }

    private static JsonSerializerOptions CreateOptions()
    {
        JsonSerializerOptions o = new JsonSerializerOptions();
        o.WriteIndented = true;
        o.IncludeFields = true;   // Point3 alanları (X, Y, Z) da yazılsın
        o.Converters.Add(new JsonStringEnumConverter());
        o.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;   // Türkçe harfler okunur kalsın
        return o;
    }
}
