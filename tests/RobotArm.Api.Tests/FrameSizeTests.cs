using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using RobotArm.Simulation;
using RobotArm.Simulation.Contract;

namespace RobotArm.Api.Tests;

/// <summary>
/// 3B çizim için eklenen alanların (frame.linkFrames, sceneObjects[].rotation ve dimsM) bir FrameBatch'i ne kadar
/// büyüttüğü. "Önceki hal", aynı yığının bu üç alan çıkarılmış JSON'udur (bu eklemelerden önceki sözleşme). Sabit sahne
/// (masa, süsler) karelerde değil RunStarted'da bir kez gider, karelere eklenmez. Sınır: en çok 2 kat. Ölçümler
/// bin/.../kare_boyu_3b_<set>.md dosyalarına yazılır (docs/web_olcumler.md).
/// </summary>
public class FrameSizeTests
{
    // Hub'ın JSON ayarı (Program.cs): camelCase, NaN emniyet ağı.
    private static readonly JsonSerializerOptions Hub = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    private const int BatchSize = 7; // 66 ms, 10 ms kare aralığı, 1× (sözleşme 4.2)

    public static TheoryData<string> Sets() => new() { "varsayilan", "ab-tasima", "cizim-yazi", "recel", "kapi" };

    [Theory]
    [MemberData(nameof(Sets))]
    public void BatchGrowsAtMostTwofold(string set)
    {
        (RobotArmParameters p, double atS, string title) = set switch
        {
            "varsayilan" => (new RobotArmParameters { DurationS = 2.0 }, 1.0, "varsayılan koşu (beşinci derece, hareket ortası)"),
            "ab-tasima" => (new RobotArmParameters { TaskKind = TaskKind.PickPlace, DurationS = 8.0 }, 7.0, "A→B taşıma (blok tutucuda)"),
            "cizim-yazi" => (new RobotArmParameters
            {
                TaskKind = TaskKind.Drawing, DurationS = 26.0,
                TaskSettings = new TaskSettings { Drawing = new DrawingSettings { Shape = DrawingShapeType.Text, Text = "KON445E" } },
            }, 25.9, "çizim \"KON445E\" (son yığın, en büyük)"),
            "recel" => (new RobotArmParameters { TaskKind = TaskKind.JamPacking, DurationS = 12.0 }, 11.0, "reçel (kavanoz tutucuda)"),
            "kapi" => (new RobotArmParameters { TaskKind = TaskKind.Door, DurationS = 8.0 }, 7.0, "kapı (kapı açılıyor, müşteriler)"),
            _ => throw new ArgumentException(set),
        };
        Frame[] batch = new RobotArmEngine(p).Run().SkipWhile(f => f.TS < atS - 1e-9).Take(BatchSize).ToArray();
        Assert.Equal(BatchSize, batch.Length);

        JsonArray now = JsonSerializer.SerializeToNode(batch, Hub)!.AsArray();
        int after = Encoding.UTF8.GetByteCount(now.ToJsonString());
        foreach (JsonNode? frame in now)
        {
            JsonObject f = frame!.AsObject();
            Assert.True(f.Remove("linkFrames"));
            foreach (JsonNode? o in f["sceneObjects"]!.AsArray())
            {
                Assert.True(o!.AsObject().Remove("rotation"));
                Assert.True(o.AsObject().Remove("dimsM"));
            }
        }
        int before = Encoding.UTF8.GetByteCount(now.ToJsonString());
        double ratio = (double)after / before;

        string Kb(int bytes) => (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, $"kare_boyu_3b_{set}.md"),
            $"| {title} | {Kb(before)} kB | {Kb(after)} kB | {ratio.ToString("0.00", CultureInfo.InvariantCulture)} |\n");
        Assert.True(ratio <= 2.0, $"{set}: {before} B → {after} B ({ratio:0.00} kat)");
    }

    [Fact]
    public void RunInfoIsSmall()
    {
        var p = new RobotArmParameters { TaskKind = TaskKind.Door, DurationS = 0.02 };
        int bytes = JsonSerializer.SerializeToUtf8Bytes(new RobotArmEngine(p).Info, Hub).Length;
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "runinfo_boyu_kapi.txt"), bytes.ToString(CultureInfo.InvariantCulture));
        Assert.InRange(bytes, 1, 16_000); // koşu başına bir kez
    }
}
