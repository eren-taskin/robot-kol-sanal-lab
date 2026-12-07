using System.Globalization;
using System.Text.Json;

namespace RobotArm.Simulation.Tests.Ral;

// RAL-TRP (RAL-TST 2.1'in test raporu) için ölçülen değerler. Her doğrulama adımı, denetimden ÖNCE,
// bin/.../ral/<kod>/s<adım>.json dosyasına ölçülen değeri ve ✓/✗'yi yazar; rapor üreticisi
// (docs/test_raporu/araclar/ral_uret.py) bu dosyaları okur. Kalan bir adımın ölçülen değeri de böylece rapora girer.
internal static class RalLog
{
    public static string Folder => Path.Combine(AppContext.BaseDirectory, "ral");

    public static string CsvFolder => Path.Combine(Folder, "csv");

    public static void Step(string code, int step, bool ok, string measured, params string[] files)
    {
        string dir = Path.Combine(Folder, code);
        Directory.CreateDirectory(dir);
        var record = new { code, step, ok, measured, files = files.Select(Path.GetFileName).ToArray() };
        File.WriteAllText(Path.Combine(dir, $"s{step}.json"), JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }));
    }

    // Koşunun dışa aktarımı (RAL.F.48 biçimi); tst/evaluate.py bunu okur.
    public static string CsvPath(string name)
    {
        Directory.CreateDirectory(CsvFolder);
        return Path.Combine(CsvFolder, name + ".csv");
    }

    // Ekranda görülen ama dışa aktarımda olmayan okumalar (durum, aşama, nesne, mesaj); tst/evaluate.py bunları da okur.
    public static void Observations(string name, object data)
    {
        Directory.CreateDirectory(CsvFolder);
        File.WriteAllText(Path.Combine(CsvFolder, name + ".obs.json"), JsonSerializer.Serialize(data, ObsOptions));
    }

    // NaN (ör. oturmadı) da yazılabilsin; Python'un json modülü NaN'ı okur.
    private static readonly JsonSerializerOptions ObsOptions = new()
    {
        WriteIndented = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals,
        IncludeFields = true,
    };

    public static string F(double v, string format = "G6") => v.ToString(format, CultureInfo.InvariantCulture);

    public static string Signed(double v, string format) => (v < 0 ? "-" : "+") + Math.Abs(v).ToString(format, CultureInfo.InvariantCulture);

    public static string E(double v) => v.ToString("0.##E+0", CultureInfo.InvariantCulture);

    public static string V(IEnumerable<double> v, string format = "G6") => "(" + string.Join(", ", v.Select(x => F(x, format))) + ")";

    public static string Mark(bool ok) => ok ? "pass" : "FAIL";
}

// Bir testin doğrulama adımları: her adım ayrı yazılır, sonunda hepsi birden denetlenir (bir ✗ testi düşürür,
// ama öbür adımların ölçülen değerleri de yazılmış olur).
internal sealed class RalSteps(string code)
{
    private readonly List<string> failed = [];

    public string Code => code;

    public bool Check(int step, bool ok, string measured, params string[] files)
    {
        RalLog.Step(code, step, ok, measured, files);
        if (!ok) failed.Add($"step {step}: {measured}");
        return ok;
    }

    public void AssertAll() => Assert.True(failed.Count == 0, code + " " + string.Join(" | ", failed));
}
