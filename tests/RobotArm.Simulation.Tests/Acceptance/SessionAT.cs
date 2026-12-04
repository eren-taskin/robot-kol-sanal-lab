using System.Globalization;
using System.Security.Cryptography;
using RobotArm.Simulation.Contract;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Tests.Integration;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Acceptance;

// OMX.AT.15, 16, 18: geçersiz giriş, sinyal dışa aktarımı, tekrarlanabilirlik.
[Trait("Category", "Acceptance")]
public class SessionAT
{
    [Fact(DisplayName = "OMX.AT.15 Invalid input")]
    public void OMX_AT_15_InvalidInput()
    {
        // Adım 1: izin verilen en küçük ve en büyük değerler kabul edilir (her biri ayrı, Sıfırla ile).
        var edges = new (string Name, Action<LabSession> Set)[]
        {
            ("payload 0 kg", s => s.Payload = new Payload(0.0)), ("payload 0.5 kg", s => s.Payload = new Payload(0.5)),
            ("gravity 0 m/s2", s => s.Environment = new GravityEnvironment("Özel", 0.0)),
            ("gravity 100 m/s2", s => s.Environment = new GravityEnvironment("Özel", 100.0)),
            ("h 50 ms", s => s.StepSizeS = 0.05), ("run time 600 s", s => s.DurationS = 600.0),
            ("q0 joint 1 = -180 deg", s => s.InitialQRad[0] = -Math.PI), ("q0 joint 1 = +180 deg", s => s.InitialQRad[0] = Math.PI),
            ("Ts 50 ms (closed loop)", s => { s.ClosedLoop = true; s.Closed.SamplePeriodS = 0.05; }),
        };
        string[] edgeErrors = edges.Select(e => { var s = new LabSession(); e.Set(s); return e.Name + ": " + Joined(s.Reset()); })
            .Where(x => !x.EndsWith(": ")).ToArray();
        var webEdges = new RobotArmParameters[]
        {
            new() { PayloadKg = 0.5 }, new() { Environment = EnvironmentType.Custom, CustomGravityMps2 = 0.0 },
            new() { Environment = EnvironmentType.Custom, CustomGravityMps2 = 100.0 }, new() { SampleTimeS = 0.05, OutputIntervalS = 0.05 },
            new() { Q0Rad = [-Math.PI, 0, 0, 0] }, new() { Q0Rad = [Math.PI, 0, 0, 0] }, new() { DurationS = 600.0 },
        };
        int webEdgeErrors = webEdges.Count(p => p.Problems().Count > 0);

        // Adım 2–4: koşmakta olan oturumda geçersiz değer; hiçbir şey uygulanmaz, koşu başlamaz.
        (string, bool) Bad(string name, string keyword, Action<LabSession> set, RobotArmParameters web)
        {
            var s = new LabSession();
            s.Advance(0.05);
            double t = s.TimeS;
            set(s);
            List<string> errors = s.Reset();
            bool ok = errors.Count > 0 && Joined(errors).Contains(keyword) && s.TimeS == t;
            return ($"{name}: \"{Joined(errors)}\"; run in use kept (t = {F(s.TimeS)} s) {s.TimeS == t}; web: \"{Joined(web.Problems())}\"",
                ok && web.Problems().Count > 0);
        }
        (string Line, bool Ok)[] bad =
        [
            Bad("q0 joint 2 = 100 deg", "Eklem 2 başlangıç açısı", s => s.InitialQRad[1] = Omx.Deg(100.0), new() { Q0Rad = [0, Omx.Deg(100.0), 0, 0] }),
            Bad("payload 0.6 kg", "Yük kütlesi", s => s.Payload = new Payload(0.6), new() { PayloadKg = 0.6 }),
            Bad("Ts 2.2 ms with h 0.5 ms", "Ts", s => { s.ClosedLoop = true; s.Closed.SamplePeriodS = 0.0022; }, new() { SampleTimeS = 0.0022 }),
        ];
        var lines = new List<string>
        {
            $"step 1: {edges.Length} edge values applied one by one, rejected: {edgeErrors.Length} {string.Join(" | ", edgeErrors)}; " +
            $"web contract: {webEdges.Length} edge values, rejected {webEdgeErrors}",
        };
        lines.AddRange(bad.Select(b => b.Line));
        lines.Add("no exception was thrown (the application never closes); every parameter shown with its unit: to be verified by demonstration (OMX.DM.4)");
        Write("OMX.AT.15", lines.ToArray());
        Assert.Empty(edgeErrors);
        Assert.Equal(0, webEdgeErrors);
        Assert.All(bad, b => Assert.True(b.Ok, b.Line));
    }

    [Fact(DisplayName = "OMX.AT.16 Signal export")]
    public void OMX_AT_16_SignalExport()
    {
        ExperimentRun r = Experiment.Run("OMX.AT.16", s => Omx.S7(s));
        string en = Export(r.Session, "en-US", "OMX.AT.16_en-US"), tr = Export(r.Session, "tr-TR", "OMX.AT.16_tr-TR");
        byte[] a = File.ReadAllBytes(en), b = File.ReadAllBytes(tr);
        string[] lines = File.ReadAllLines(tr);
        string[] header = lines[0].Split(',');
        bool units = header.All(h => h.Contains('_'));
        int badRows = lines.Skip(1).Count(l => l.Split(',').Length != header.Length);
        Write("OMX.AT.16",
            $"S7 exported under en-US and tr-TR: {a.Length} and {b.Length} bytes, identical {a.AsSpan().SequenceEqual(b)}",
            $"header: {header.Length} signals, each with its unit: {units}; {lines.Length - 1} rows for {r.Session.History.Count} samples; " +
            $"rows with a different cell count: {badRows}; comma separator, decimal point (first row \"{lines[1][..Math.Min(60, lines[1].Length)]}...\")",
            "to be verified by demonstration: WinForms 'CSV kaydet' opens the save dialog, the file opens in a text editor, and the " +
            "same with Windows set to the Turkish region (the web version has no CSV export)");
        Assert.True(a.AsSpan().SequenceEqual(b));
        Assert.True(units);
        Assert.Equal(r.Session.History.Count + 1, lines.Length);
        Assert.Equal(0, badRows);
    }

    [Fact(DisplayName = "OMX.AT.18 Repeatability")]
    public void OMX_AT_18_Repeatability()
    {
        ExperimentRun first = Experiment.Run("OMX.AT.18_run1", s => Omx.S8(s));
        ExperimentRun second = Experiment.Run("OMX.AT.18_run2", s => Omx.S8(s));
        byte[] a = File.ReadAllBytes(first.CsvPath), b = File.ReadAllBytes(second.CsvPath);
        Write("OMX.AT.18",
            $"S8 run and exported twice: {a.Length} and {b.Length} bytes, SHA-256 {Hash(a)} and {Hash(b)}, identical byte for byte {a.AsSpan().SequenceEqual(b)}");
        Assert.True(a.AsSpan().SequenceEqual(b));
    }

    private static string Export(LabSession s, string culture, string name)
    {
        CultureInfo saved = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try { return SaveCsv(name, s); }
        finally { CultureInfo.CurrentCulture = saved; }
    }

    private static string Joined(List<string> errors) => string.Join(" ", errors);

    private static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data))[..16].ToLowerInvariant();
}
