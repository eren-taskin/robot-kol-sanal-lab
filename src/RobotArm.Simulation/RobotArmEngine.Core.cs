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

    private LabSession _session = null!;

    // Kalemin kâğıda bıraktığı mürekkep (çizim görevi). WinForms formu da aynı ToolTrail'i her ilerlemeden sonra
    // Append(yeni örnekler, TaskStatus) ile doldurur; uç izi (PathEnabled) web'de sayfanın işidir, kapalıdır.
    private readonly ToolTrail _trail = new() { PathEnabled = false };

    // Koşuyu kurar: oturum, kol, çözücü, kontrolcü, görev, başlangıç durumu (Başlat düğmesinin yaptığı).
    private void BuildRun()
    {
        _session = SessionBuilder.Create(_parameters);
        List<string> errors = _session.Reset();
        if (errors.Count > 0) throw new ArgumentException(string.Join(" ", errors), "parameters");
        _trail.Clear();
        _trail.Append(_session.History, _session.TaskStatus);
        BuildStaticScene();
    }

    // Süre doldu ya da koşu durdu.
    private bool Finished => !_session.CanContinue;

    // Bir kare aralığı ilerletir; model durursa StopReason özelliğini yazar.
    private void AdvanceOneFrame()
    {
        List<SimulationSample> fresh = _session.Advance(_parameters.OutputIntervalS);
        _trail.Append(fresh, _session.TaskStatus);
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
            Math.Clamp(r.GripperOpening, 0.0, 1.0), // çekirdekte yuvarlama ≈ −4e-17 olabilir; sözleşme 0–1
            status is not null && status.DrawingAt(t),
            SceneObjects(r, carried, last.Q),
            Warning(_session.Collision),
            r.StatusText,
            r.BlockText);
    }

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
