using System;
using System.Collections.Generic;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests.Experiments;

/// <summary>
/// Genişletilmiş karşılaştırmanın senaryoları (A–E) ve kontrolcü satırları. Referans hareket RAL-NMP'deki gibidir:
/// q0 = [0, −0,6, 0,3, 0,6] rad, 2 s'lik beşinci derece eğriyle [0,5, −0,2, 0,2, 0,8] rad'a, koşu 3 s. Görevler
/// varsayılan ayarlarıyla, q0 = 0'dan başlar; koşu süresi plan süresi + 1 s'dir (hızlı çubuktaki gibi). Görev ölçütü
/// 2 s'lik yaklaşmadan (çemberde 4 s'den) sonraki en büyük tutucu hatasıdır.
/// </summary>
public static class WideScenarios
{
    /// <summary>Reçel paketleme ≈ 44 s sürer; kullanıcı onaylayana dek A ve D gruplarına katılmaz.</summary>
    public static bool IncludeLongTasks = false;

    private static readonly double[] RefStart = { 0.0, -0.6, 0.3, 0.6 }, RefGoal = { 0.5, -0.2, 0.2, 0.8 };

    /// <summary>Karşılaştır sayfasındaki bütün kontrolcüler; PS-STSMC bulanık kapalı ve açık ayrı satır.</summary>
    public static List<ControllerVariant> Controllers(bool withStartAtMax)
    {
        List<ControllerVariant> list = new List<ControllerVariant>
        {
            new ControllerVariant("PID", ControllerKind.Pid, false, false),
            new ControllerVariant("CT", ControllerKind.ComputedTorque, false, false),
            new ControllerVariant("STSMC", ControllerKind.SuperTwisting, false, false),
            new ControllerVariant("FF-STSMC", ControllerKind.FeedForwardSuperTwisting, false, false),
            new ControllerVariant("PD+G", ControllerKind.PdGravity, false, false),
            new ControllerVariant("PS-STSMC, bulanık kapalı", ControllerKind.PayloadSignature, false, false),
            new ControllerVariant("PS-STSMC, bulanık açık", ControllerKind.PayloadSignature, true, false),
        };
        if (withStartAtMax)
        {
            list.Add(new ControllerVariant("PS-STSMC, m̂(0) = m_max, bulanık kapalı", ControllerKind.PayloadSignature, false, true));
            list.Add(new ControllerVariant("PS-STSMC, m̂(0) = m_max, bulanık açık", ControllerKind.PayloadSignature, true, true));
        }
        return list;
    }

    /// <summary>Bütün senaryolar, grup sırasıyla.</summary>
    public static List<Scenario> All()
    {
        List<Scenario> list = new List<Scenario>();
        list.AddRange(GroupA());
        list.AddRange(GroupB());
        list.AddRange(GroupC());
        list.AddRange(GroupD());
        list.AddRange(GroupE());
        return list;
    }

    /// <summary>Referans hareket: kol yükü ve modelin tahmini yükü (kg); extra ortam, algılayıcı ya da model hatasını kurar.</summary>
    public static Scenario RefMotion(string group, string name, double armKg, double modelKg, Action<LabSession> extra = null)
    {
        return new Scenario(group, name, s =>
        {
            s.ClosedLoop = true;
            s.Closed.Task = TaskKind.JointQuintic;
            s.InitialQRad = (double[])RefStart.Clone();
            s.Closed.TargetQRad = (double[])RefGoal.Clone();
            s.Closed.StartTimeS = 0.0;
            s.Closed.MotionDurationS = 2.0;
            s.DurationS = 3.0;
            s.Payload = new Payload(armKg);
            s.Closed.EstimatedPayloadKg = modelKg;
            extra?.Invoke(s);
        });
    }

    /// <summary>Görev: taşınan nesnenin kütlesi (kg; 0'dan küçükse varsayılan) ve modelin tahmini yükü (kg).</summary>
    public static Scenario TaskRun(string group, string name, TaskKind task, double objectKg, double modelKg, Action<LabSession> extra = null)
    {
        Scenario sc = new Scenario(group, name, s =>
        {
            s.ClosedLoop = true;
            s.Closed.Task = task;
            if (objectKg >= 0.0)
                s.Closed.BlockMassKg = objectKg;
            s.Closed.EstimatedPayloadKg = modelKg;
            extra?.Invoke(s);
            s.DurationS = Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed)) + 1.0;
        });
        sc.TaskMetricFromS = 2.0;
        return sc;
    }

    private static List<Scenario> GroupA()
    {
        const string g = "A · görevler";
        List<Scenario> list = new List<Scenario>();
        foreach (double kg in new[] { 0.1, 0.3 })
        {
            string m = " (" + kg.ToString("0.0") + " kg)";
            list.Add(TaskRun(g, "A→B taşıma" + m, TaskKind.PickPlace, kg, 0.0));
            list.Add(TaskRun(g, "Kutuya bırakma" + m, TaskKind.BoxDrop, kg, 0.0));
            list.Add(TaskRun(g, "Engelden kaçınma" + m, TaskKind.Obstacle, kg, 0.0));
            list.Add(TaskRun(g, "Üst üste dizme" + m, TaskKind.Stack, kg, 0.0));
            if (IncludeLongTasks)
                list.Add(TaskRun(g, "Reçel paketleme" + m, TaskKind.JamPacking, kg, 0.0));
        }
        list.Add(TaskRun(g, "Basket (top 0,03 kg)", TaskKind.Basketball, -1.0, 0.0));
        list.Add(TaskRun(g, "Restoran kapısı (2 müşteri)", TaskKind.Door, -1.0, 0.0));
        Scenario circle = new Scenario(g, "Çember (yüksüz)", s => { s.ClosedLoop = true; s.Closed.Task = TaskKind.Circle; });
        circle.TaskMetricFromS = 4.0;
        list.Add(circle);
        list.Add(TaskRun(g, "Çizim (\"ITU\")", TaskKind.Drawing, -1.0, 0.0, s =>
        {
            s.Closed.DrawingShape = DrawingShape.Text;
            s.Closed.DrawingText = "ITU";
        }));
        return list;
    }

    private static List<Scenario> GroupB()
    {
        const string g = "B · yük belirsizliği";
        double[,] pairs = { { 0.3, 0.0 }, { 0.0, 0.3 }, { 0.5, 0.0 }, { 0.0, 0.5 }, { 0.3, 0.3 } };
        List<Scenario> list = new List<Scenario>();
        for (int k = 0; k < pairs.GetLength(0); k++)
        {
            double arm = pairs[k, 0], model = pairs[k, 1];
            string tag = "kol " + arm.ToString("0.0") + " / model " + model.ToString("0.0");
            Scenario a = RefMotion(g, "Referans hareket, " + tag, arm, model);
            Scenario b = TaskRun(g, "A→B taşıma, blok " + arm.ToString("0.0") + " / model " + model.ToString("0.0"), TaskKind.PickPlace, arm, model);
            a.WithStartAtMax = b.WithStartAtMax = true;
            list.Add(a);
            list.Add(b);
        }
        return list;
    }

    private static List<Scenario> GroupC()
    {
        const string g = "C · model hatası";
        string[] names = { "kütleler +%20", "kütleler −%20", "sürtünme ×0,5", "sürtünme ×2" };
        double[] mass = { 1.2, 0.8, 1.0, 1.0 }, friction = { 1.0, 1.0, 0.5, 2.0 };
        List<Scenario> list = new List<Scenario>();
        for (int k = 0; k < names.Length; k++)
        {
            double km = mass[k], kf = friction[k];
            Action<LabSession> err = s => { s.Closed.ModelMassScale = km; s.Closed.ModelFrictionScale = kf; };
            list.Add(RefMotion(g, "Referans hareket (kol 0,3 / model 0,3), " + names[k], 0.3, 0.3, err));
            list.Add(TaskRun(g, "A→B taşıma (0,1 kg), " + names[k], TaskKind.PickPlace, 0.1, 0.0, err));
        }
        return list;
    }

    private static List<Scenario> GroupD()
    {
        const string g = "D · ortam";
        List<Scenario> list = new List<Scenario>();
        foreach (GravityEnvironment env in new[] { GravityEnvironment.Moon(), GravityEnvironment.HighG() })
        {
            GravityEnvironment e = env;
            Action<LabSession> set = s => s.Environment = new GravityEnvironment(e.Name, e.GravityMps2);
            list.Add(TaskRun(g, "A→B taşıma (0,1 kg), " + e.Name, TaskKind.PickPlace, 0.1, 0.0, set));
            if (IncludeLongTasks)
                list.Add(TaskRun(g, "Reçel paketleme (0,1 kg), " + e.Name, TaskKind.JamPacking, 0.1, 0.0, set));
        }
        return list;
    }

    private static List<Scenario> GroupE()
    {
        const string g = "E · algılayıcı";
        string[] names = { "kodlayıcı 4096 + 1 mrad", "kodlayıcı 4096 + 3 mrad", "Ts = 4 ms" };
        List<Scenario> list = new List<Scenario>();
        for (int k = 0; k < names.Length; k++)
        {
            int kind = k;
            Action<LabSession> set = s =>
            {
                if (kind < 2)
                {
                    s.Closed.Sensor = SensorKind.Encoder;
                    s.Closed.EncoderCounts = 4096;
                    s.Closed.NoiseStdDevRad = kind == 0 ? 0.001 : 0.003;
                }
                else
                    s.Closed.SamplePeriodS = 0.004;
            };
            list.Add(RefMotion(g, "Referans hareket (kol 0,3 / model 0), " + names[k], 0.3, 0.0, set));
            list.Add(TaskRun(g, "A→B taşıma (0,1 kg), " + names[k], TaskKind.PickPlace, 0.1, 0.0, set));
        }
        return list;
    }
}
