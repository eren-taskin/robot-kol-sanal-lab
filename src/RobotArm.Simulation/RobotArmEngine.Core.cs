#nullable enable
using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;
using CoreTaskKind = RobotArm.Simulation.Session.TaskKind;

namespace RobotArm.Simulation;

// Motorun gerçek çekirdeğe bağlanan yarısı. Koşuyu WinForms'taki gibi LabSession ilerletir: parametreler oturuma yazılır,
// Reset ile kurulur, her karede Advance(outputIntervalS) çağrılır (oynatma hızı 1). Formun zamanlayıcısı
// Advance(geçen gerçek süre) çağırıyordu; motor saat bilmez. LabSession bütün örnekler bitmiş olarak ilerlediği için
// (örnek ya da adım bölünmez) iki yol aynı örnekleri, aynı sırayla hesaplar.
public sealed partial class RobotArmEngine
{
    // LabSession bütün örnekleri History'de biriktirir (WinForms grafikleri için). Web'de geçmişi sayfa tutar; liste bu
    // sınırı aşınca son iki örnek bırakılır. Fiziği etkilemez.
    private const int HistoryLimit = 4096;

    // Taşınan nesnenin, tutucuya göre takım eğiminden farkı: dik tutucuda (eğim π/2) nesne dik durur.
    private const double UprightToolPitchRad = Math.PI / 2.0;

    // A→B taşımada masadaki hedef alanlarının boyu, m (WinForms 3B sahnesindeki pedin boyu).
    private const double SpotSizeM = 0.06;

    private LabSession _session = null!;

    // Koşuyu kurar: oturum, kol, çözücü, kontrolcü, görev, başlangıç durumu (Başlat düğmesinin yaptığı).
    private void BuildRun()
    {
        _session = SessionBuilder.Create(_parameters);
        List<string> errors = _session.Reset();
        if (errors.Count > 0) throw new ArgumentException(string.Join(" ", errors), "parameters");
    }

    // Süre doldu ya da koşu durdu.
    private bool Finished => !_session.CanContinue;

    // Bir kare aralığı ilerletir; model durursa StopReason özelliğini yazar.
    private void AdvanceOneFrame()
    {
        _session.Advance(_parameters.OutputIntervalS);
        _session.TrimHistory(HistoryLimit);
        StopReason = _session.IsStopped ? _session.StatusMessage : null;
    }

    // Yeni referans hareket: o anki referanstan hemen başlar (startTimeS kullanılmaz). Hub önce reference.Problems ile
    // denetler; burada yeniden denetlenir ki geçersiz bir giriş koşuyu bozmasın. Açık çevrimde ve plan görevinde yok sayılır.
    private void ApplyReference(Contract.TaskKind taskKind, ReferenceSettings reference)
    {
        IReferenceTask? current = _session.ReferenceTask;
        if (current is null || !TaskSettings.IsReference(_parameters.TaskKind) || !TaskSettings.IsReference(taskKind)
            || reference is null || reference.Problems(taskKind).Count > 0)
            return;
        double t = _session.TimeS;
        double[] start = current.At(t).Q;
        ClosedLoopSettings shown = _session.Closed; // durum etiketinin aşaması bunu okur; koşu kendi kopyasını kullanır
        IReferenceTask next;
        if (taskKind == Contract.TaskKind.JointStep)
        {
            next = new JointStepTask(start, reference.TargetQRad, t);
            shown.TargetQRad = (double[])reference.TargetQRad.Clone();
        }
        else if (taskKind == Contract.TaskKind.Cartesian)
        {
            var target = new Point3(reference.TargetPosM[0], reference.TargetPosM[1], reference.TargetPosM[2]);
            QuinticTask? move = CartesianTask.Create(_session.Parameters, start, target, reference.PitchRad, reference.ElbowUp,
                t, reference.MotionDurationS, out _);
            if (move is null) return;
            next = move;
            shown.CartesianTarget = target;
            shown.PitchRad = reference.PitchRad;
            shown.ElbowUp = reference.ElbowUp;
        }
        else
        {
            next = new QuinticTask(start, reference.TargetQRad, t, reference.MotionDurationS);
            shown.TargetQRad = (double[])reference.TargetQRad.Clone();
        }
        _session.ReplaceReferenceTask(next);
        shown.Task = (CoreTaskKind)(int)taskKind;
        shown.StartTimeS = t;
        shown.MotionDurationS = reference.MotionDurationS;
    }

    // Yeni gerçek yük (taşınan nesne hariç); kontrolcünün tahmini yükü değişmez. Hub önce PayloadProblems ile denetler.
    private void ApplyPayload(double payloadKg)
    {
        if (_parameters.PayloadProblems(payloadKg).Count > 0) return;
        _session.ChangePayloadKg(payloadKg);
    }

    // Sayfanın gösterdiği değerler, koşunun şu anki durumundan. Diziler kopyalanır: kare başka bir iş parçacığında JSON'a
    // yazılırken model ilerlemeye devam eder.
    private Frame Snapshot()
    {
        SimulationSample last = _session.History[_session.History.Count - 1];
        LiveReadout r = _session.Readout();
        ITaskStatus? status = _session.TaskStatus;
        double t = last.TimeS;
        bool carried = status is not null && status.CarryingAt(t);
        double[]? error = null;
        double? maxError = null;
        if (last.QRef is not null)
        {
            error = new double[4];
            double worst = 0.0;
            for (int i = 0; i < 4; i++)
            {
                error[i] = last.QRef[i] - last.Q[i];
                worst = Math.Max(worst, Math.Abs(error[i]));
            }
            maxError = worst;
        }
        return new Frame(
            t,
            Copy(last.Q),
            Copy(last.Qd),
            last.QRef is null ? null : Copy(last.QRef),
            error,
            maxError,
            Copy(last.Tau),
            [last.ToolX, last.ToolY, last.ToolZ],
            Points(_session.CurrentJointPositions()),
            PayloadNow(last, carried),
            Defined(r.EstimatedPayloadKg),
            Defined(r.GainScale),
            r.Phase,
            r.GripperOpening,
            status is not null && status.DrawingAt(t),
            SceneObjects(r, carried, last.Q),
            Warning(_session.Collision),
            r.StatusText);
    }

    // O anki gerçek yük. A→B taşımada tesisin yükü kavrama anından sonraki ilk kontrolcü örneğinde değişir (ZOH);
    // karedeki "carried" ile tutarlı olsun diye o andaki değer verilir: temel yük + tutucudaysa blok.
    private double PayloadNow(SimulationSample last, bool carried)
    {
        if (!IsPickPlace) return last.PayloadKg;
        return _session.Payload.MassKg + (carried ? _session.Closed.BlockMassKg : 0.0);
    }

    private bool IsPickPlace => _session.ClosedLoop && _session.Closed.Task == CoreTaskKind.PickPlace;

    // A→B taşımanın nesneleri: spotA, spotB, block1. Diğer görevlerde sahne boştur.
    private SceneObject[] SceneObjects(LiveReadout r, bool carried, double[] q)
    {
        if (!IsPickPlace) return [];
        Point3[] spots = TaskGeometry.Spots(_session.Closed);
        var list = new List<SceneObject> { Spot("spotA", spots[0]), Spot("spotB", spots[1]) };
        if (r.BlockCenter is not null)
        {
            double size = PickPlacePlan.BlockSizeM;
            double pitch = carried ? ForwardKinematics.ToolPitch(q) - UprightToolPitchRad : 0.0;
            list.Add(new SceneObject("block1", SceneObjectType.Block, Xyz(r.BlockCenter), r.BlockYawRad, pitch,
                [size, size, size], carried, r.BlockText, null));
        }
        return list.ToArray();
    }

    private static SceneObject Spot(string id, Point3 c) =>
        new(id, SceneObjectType.Spot, [c.X, c.Y, 0.0], Math.Atan2(c.Y, c.X), 0.0, [SpotSizeM, SpotSizeM, 0.0], false, "", null);

    private static CollisionWarning? Warning(CollisionHit? hit) =>
        hit is null ? null : new CollisionWarning(hit.Describe(), hit.At is null ? [0.0, 0.0, 0.0] : Xyz(hit.At));

    private static double[] Xyz(Point3 p) => [p.X, p.Y, p.Z];

    private static double[][] Points(Point3[] points)
    {
        var result = new double[points.Length][];
        for (int k = 0; k < points.Length; k++) result[k] = Xyz(points[k]);
        return result;
    }

    private static double[] Copy(double[] values) => (double[])values.Clone();

    // Çekirdek "tanımsız"ı NaN ile gösterir; sayfaya null gider (JSON'da NaN yazılmaz).
    private static double? Defined(double value) => double.IsNaN(value) ? null : value;
}
