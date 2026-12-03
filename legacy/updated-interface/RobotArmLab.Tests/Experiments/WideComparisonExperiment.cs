using System;
using System.Collections.Generic;
using System.IO;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests.Experiments;

/// <summary>
/// PS-STSMC için genişletilmiş karşılaştırma (A–E grupları ve eski deneylerden beşi). Normal test koşusunda çalışmaz:
/// yalnız RAL_EXPERIMENT=1 ortam değişkeniyle ve "Category=Experiment" süzgeciyle koşar, sonuçları
/// docs/karsilastirma_genis.md (tablo bölgesi) ve docs/karsilastirma_genis.csv dosyalarına yazar. RAL_EXPERIMENT_LONG=1
/// ise 30 s'den uzun reçel paketleme koşuları da eklenir.
/// </summary>
public class WideComparisonExperiment
{
    /// <summary>Eski deneylerin (docs/ps_stsmc_sonuclari.md) grubu.</summary>
    public const string OldGroup = "Eski deneylerden yeniden koşulanlar (ps_stsmc_sonuclari.md)";

    [Fact]
    [Trait("Category", "Experiment")]
    public void RunWideComparison()
    {
        if (Environment.GetEnvironmentVariable("RAL_EXPERIMENT") != "1")
            return;   // normal test koşusunda hiçbir şey yapmaz
        WideScenarios.IncludeLongTasks = Environment.GetEnvironmentVariable("RAL_EXPERIMENT_LONG") == "1";
        List<Scenario> scenarios = WideScenarios.All();
        scenarios.AddRange(OldExperiments());
        List<ExperimentRow> rows = new List<ExperimentRow>();
        foreach (Scenario sc in scenarios)
        {
            foreach (ControllerVariant v in WideScenarios.Controllers(sc.WithStartAtMax))
                rows.Add(ExperimentRunner.Run(sc, v));
        }
        string docs = DocsFolder();
        ExperimentReport.WriteCsv(Path.Combine(docs, "karsilastirma_genis.csv"), rows);
        ExperimentReport.WriteMarkdown(Path.Combine(docs, "karsilastirma_genis.md"), rows);
        Assert.NotEmpty(rows);
    }

    /// <summary>
    /// Eski 12 deneyden beşi, belgedeki kurulumla: referans hareket Dünya ve Ay (kol 0,3 / model 0), çember (kol 0,3 /
    /// model 0, 10 s, referans duruştan), al-bırak (0,3 kg blok, model 0, süre plan süresi) ve kodlayıcı 4096 + 1 mrad (referans hareket).
    /// </summary>
    public static List<Scenario> OldExperiments()
    {
        string g = OldGroup;
        List<Scenario> list = new List<Scenario>
        {
            WideScenarios.RefMotion(g, "Tablo 4: Dünya, kol 0,3 / model 0", 0.3, 0.0),
            WideScenarios.RefMotion(g, "Tablo 4: Ay, kol 0,3 / model 0", 0.3, 0.0,
                s => s.Environment = GravityEnvironment.Moon()),
            WideScenarios.RefMotion(g, "Tablo 5: kodlayıcı 4096 + 1 mrad, kol 0,3 / model 0", 0.3, 0.0, s =>
            {
                s.Closed.Sensor = RobotArmLab.Core.Simulation.SensorKind.Encoder;
                s.Closed.EncoderCounts = 4096;
                s.Closed.NoiseStdDevRad = 0.001;
            }),
        };
        Scenario circle = new Scenario(g, "Tablo 5: çember, kol 0,3 / model 0", s =>
        {
            s.ClosedLoop = true;
            s.Closed.Task = TaskKind.Circle;
            s.InitialQRad = new double[] { 0.0, -0.6, 0.3, 0.6 };   // belgedeki gibi referans duruştan
            s.Payload = new Payload(0.3);
            s.Closed.EstimatedPayloadKg = 0.0;
        });
        circle.TaskMetricFromS = 4.0;
        list.Add(circle);
        Scenario pick = new Scenario(g, "Tablo 5: al-bırak, 0,3 kg blok, model 0", s =>
        {
            s.ClosedLoop = true;
            s.Closed.Task = TaskKind.PickPlace;
            s.Closed.BlockMassKg = 0.3;
            s.DurationS = Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed));
        });
        pick.TaskMetricFromS = 2.0;
        list.Add(pick);
        return list;
    }

    // Depodaki updated-interface/docs klasörü: test derlemesinden yukarı çıkılarak bulunur.
    private static string DocsFolder()
    {
        DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "RobotArmLab.Forms")))
            dir = dir.Parent;
        if (dir == null)
            throw new DirectoryNotFoundException("updated-interface klasörü bulunamadı.");
        return Path.Combine(dir.FullName, "docs");
    }
}
