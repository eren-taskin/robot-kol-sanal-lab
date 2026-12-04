using System.Globalization;
using System.Text;
using RobotArm.Simulation.Contract;
using Legacy = RobotArmLab.Core.Session;
using LegacyModel = RobotArmLab.Core.Model;

namespace RobotArm.Simulation.Tests;

// Kılavuz Tablo 6, adım 2: aynı ayarla web motoru ve WinForms çekirdeği basamağı basamağına aynı sonucu vermelidir.
// İkisi aynı C# kodunu koşar; her fark taşımada bir hatadır. Beklenen fark tam 0'dır (Assert.Equal double'da tamdır).
//
// WinForms yolu: legacy/updated-interface/RobotArmLab.Core'un LabSession'ı; formun zamanlayıcısı gibi 20–50 ms arası
// değişen gerçek süre dilimleriyle Advance (sabit tohumlu Random), CanContinue false olana dek.
// Web yolu: RobotArmEngine.Run, baştan sona; her karede bir kare aralığı (10 ms).
// Her set için son durum ve fark bin/.../esitlik_<set>.md dosyasına yazılır (docs/web_olcumler.md, "Adım 2").
public class EqualityTests
{
    public static TheoryData<string> Sets() => new()
    {
        "serbest-dusus", "ct-kol03-model03", "stsmc-kol03-model0", "ps-stsmc-bulanik-kol03-model0", "ab-tasima-ps-stsmc",
    };

    [Theory]
    [MemberData(nameof(Sets))]
    public void WebAndWinFormsCoresGiveTheSameRun(string set)
    {
        (RobotArmParameters web, Action<Legacy.LabSession> legacy, string title) = Build(set);

        // WinForms yolu
        var old = new Legacy.LabSession();
        legacy(old);
        Assert.Empty(old.Reset());
        var clock = new Random(20261204);
        int calls = 0;
        while (old.CanContinue)
        {
            old.Advance(0.02 + 0.03 * clock.NextDouble());
            calls++;
        }

        // Web yolu
        var engine = new RobotArmEngine(web);
        List<Frame> frames = engine.Run().ToList();

        // Her kare, WinForms'un aynı andaki örneğiyle aynı olmalı (geçmişin k. örneği k·h anındadır).
        double h = web.StepS;
        foreach (Frame f in frames)
        {
            var sample = old.History[(int)Math.Round(f.TS / h)];
            Assert.Equal(sample.TimeS, f.TS);
            Assert.Equal(sample.Q, f.QRad);
            Assert.Equal(sample.Qd, f.QDotRad);
            Assert.Equal(sample.Tau, f.TauNm);
        }

        var last = old.History[^1];
        Frame end = frames[^1];
        Assert.Equal(last.TimeS, end.TS);
        Assert.Equal(last.Q, end.QRad);
        Assert.Equal(last.Qd, end.QDotRad);
        Assert.Equal(old.IsStopped ? old.StatusMessage : null, engine.StopReason);

        WriteRow(set, title, last.TimeS, end.TS, last.Q, end.QRad, last.Qd, end.QDotRad,
            $"{calls} Advance çağrısı; {(old.IsStopped ? old.StatusMessage : "Süre doldu.")}",
            $"{frames.Count} kare; {engine.StopReason ?? "süre doldu"}");
    }

    // Ayar setleri: web parametreleri ve aynısının eski oturuma yazılışı. Yazılmayan her ayar iki tarafta da varsayılandır.
    private static (RobotArmParameters, Action<Legacy.LabSession>, string) Build(string set) => set switch
    {
        "serbest-dusus" => (
            new RobotArmParameters { LoopMode = LoopMode.OpenLoop, DurationS = 2.0 },
            s => { s.ClosedLoop = false; s.DurationS = 2.0; },
            "Açık çevrim serbest düşüş (Dünya, giriş 0, 2 s)"),
        "ct-kol03-model03" => (
            new RobotArmParameters { Controller = ControllerType.ComputedTorque, PayloadKg = 0.3, EstimatedPayloadKg = 0.3, DurationS = 4.0 },
            s => Closed(s, Legacy.ControllerKind.ComputedTorque, 0.3, 0.3, 4.0),
            "CT (kol 0,3 kg / model 0,3 kg; 4 s)"),
        "stsmc-kol03-model0" => (
            new RobotArmParameters { Controller = ControllerType.SuperTwisting, PayloadKg = 0.3, EstimatedPayloadKg = 0.0, DurationS = 4.0 },
            s => Closed(s, Legacy.ControllerKind.SuperTwisting, 0.3, 0.0, 4.0),
            "STSMC (kol 0,3 kg / model 0; 4 s)"),
        "ps-stsmc-bulanik-kol03-model0" => (
            new RobotArmParameters { Controller = ControllerType.PayloadSignature, PayloadKg = 0.3, EstimatedPayloadKg = 0.0, DurationS = 4.0 },
            s => { Closed(s, Legacy.ControllerKind.PayloadSignature, 0.3, 0.0, 4.0); s.Closed.PayloadSignature.FuzzyEnabled = true; },
            "PS-STSMC bulanık açık (kol 0,3 kg / model 0; 4 s)"),
        "ab-tasima-ps-stsmc" => (
            new RobotArmParameters { TaskKind = TaskKind.PickPlace, DurationS = 20.0 },
            s => { Closed(s, Legacy.ControllerKind.PayloadSignature, 0.0, 0.0, 20.0); s.Closed.Task = Legacy.TaskKind.PickPlace; },
            "A→B taşıma, PS-STSMC (blok 0,1 kg; 20 s)"),
        _ => throw new ArgumentException(set),
    };

    private static void Closed(Legacy.LabSession s, Legacy.ControllerKind controller, double payloadKg, double modelKg, double durationS)
    {
        s.ClosedLoop = true;
        s.Closed.Controller = controller;
        s.Payload = new LegacyModel.Payload(payloadKg);
        s.Closed.EstimatedPayloadKg = modelKg;
        s.DurationS = durationS;
    }

    private static void WriteRow(string set, string title, double tOld, double tWeb, double[] qOld, double[] qWeb,
        double[] qdOld, double[] qdWeb, string endOld, string endWeb)
    {
        var md = new StringBuilder();
        md.AppendLine($"| {title} | t (s) | {R(tOld)} | {R(tWeb)} | {R(tWeb - tOld)} |");
        md.AppendLine($"| | q (rad) | {R(qOld)} | {R(qWeb)} | {R(Diff(qWeb, qOld))} |");
        md.AppendLine($"| | q̇ (rad/s) | {R(qdOld)} | {R(qdWeb)} | {R(Diff(qdWeb, qdOld))} |");
        md.AppendLine($"| | bitiş | {endOld} | {endWeb} | |");
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, $"esitlik_{set}.md"), md.ToString());
    }

    private static double[] Diff(double[] a, double[] b) => a.Select((x, i) => x - b[i]).ToArray();

    private static string R(double v) => v.ToString("R", CultureInfo.InvariantCulture);

    private static string R(double[] v) => "[" + string.Join(", ", v.Select(R)) + "]";
}
