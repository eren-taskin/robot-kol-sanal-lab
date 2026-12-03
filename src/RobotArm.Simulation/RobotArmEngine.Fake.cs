#nullable enable
using System;
using RobotArm.Simulation.Contract;

namespace RobotArm.Simulation;

// GEÇİCİ, SAHTE MOTOR. YALNIZCA GELİŞTİRME İÇİN.
// Eklem açılarını sinüsle değiştirir ki Alper (Api) ve Hasan Ata (Web) gerçek motoru beklemeden çalışabilsin.
// Burada fizik, kontrolcü ve çözücü YOKTUR; tork, hata, kestirim, aşama ve blok konumu uydurmadır. Kol geometrisi de
// kabadır, yalnız çizilebilir bir şekil versin diye vardır. Eren gerçek çekirdeği bağlayınca bu dosya silinecek.
public sealed partial class RobotArmEngine
{
    private static readonly string[] FakeNames = ["PID", "CT", "STSMC", "FF-STSMC", "PD+G", "PS-STSMC"];

    // A→B taşımanın aşamaları ve süreleri (bir bacak 7,4 s).
    private static readonly (string Phase, double S, double Gripper, bool Carried)[] FakeLeg =
    [
        ("uzanıyor", 1.0, 1.0, false), ("kavrıyor", 0.5, 0.0, true), ("kaldırıyor", 1.0, 0.0, true),
        ("taşıyor", 2.0, 0.0, true), ("indiriyor", 1.0, 0.0, true), ("bırakıyor", 0.5, 1.0, false),
        ("geri çekiliyor", 1.0, 1.0, false), ("bekliyor", 0.4, 1.0, false),
    ];

    private long _fakeFrame;
    private double _fakePayloadKg;
    private double[] _fakeFromRad = [];
    private double[] _fakeToRad = [];
    private double _fakeMoveStartS;
    private double _fakeMoveS;

    private bool FakeClosed => _parameters.LoopMode == LoopMode.ClosedLoop;

    private bool FakePickPlace => FakeClosed && _parameters.TaskKind == TaskKind.PickPlace;

    private double FakeTimeS => Math.Min(_fakeFrame * _parameters.OutputIntervalS, _parameters.DurationS);

    private bool FakeFinished => FakeTimeS >= _parameters.DurationS - 1e-9;

    private void FakeBuild()
    {
        _fakePayloadKg = _parameters.PayloadKg;
        _fakeFromRad = _fakeToRad = (double[])_parameters.Q0Rad.Clone();
        if (FakeClosed && TaskSettings.IsReference(_parameters.TaskKind))
            FakeMove(_parameters.TaskKind, _parameters.Reference, _parameters.Reference.StartTimeS);
    }

    private void FakeAdvance() => _fakeFrame++;

    private void FakeApplyPayload(double payloadKg) => _fakePayloadKg = payloadKg;

    private void FakeApplyReference(TaskKind kind, ReferenceSettings reference) => FakeMove(kind, reference, FakeTimeS);

    // Kartezyen hedef ters kinematik ister, sahte modda yok sayılır.
    private void FakeMove(TaskKind kind, ReferenceSettings reference, double startS)
    {
        if (kind == TaskKind.Cartesian) return;
        double[] from = FakeCenter(FakeTimeS);
        _fakeFromRad = from;
        _fakeToRad = (double[])reference.TargetQRad.Clone();
        _fakeMoveStartS = startS;
        _fakeMoveS = kind == TaskKind.JointStep ? 0.0 : reference.MotionDurationS;
    }

    private double[] FakeCenter(double t)
    {
        double x = t < _fakeMoveStartS ? 0.0 : _fakeMoveS <= 0.0 ? 1.0 : Math.Min((t - _fakeMoveStartS) / _fakeMoveS, 1.0);
        double s = x * x * (3.0 - 2.0 * x);
        var center = new double[4];
        for (int i = 0; i < 4; i++) center[i] = _fakeFromRad[i] + s * (_fakeToRad[i] - _fakeFromRad[i]);
        return center;
    }

    private Frame FakeSnapshot()
    {
        double t = FakeTimeS;
        double[] center = FakeCenter(t);
        var q = new double[4];
        var qDot = new double[4];
        var error = new double[4];
        var tau = new double[4];
        double maxError = 0.0;
        double amplitude = FakePickPlace ? 0.3 : 0.05;
        for (int i = 0; i < 4; i++)
        {
            double w = 2.0 * Math.PI * 0.2 * (i + 1);
            q[i] = center[i] + amplitude * Math.Sin(w * t);
            qDot[i] = amplitude * w * Math.Cos(w * t);
            error[i] = center[i] - q[i];
            tau[i] = 0.5 * Math.Sin(w * t) + _fakePayloadKg;
            maxError = Math.Max(maxError, Math.Abs(error[i]));
        }
        double[][] joints = FakeJoints(q);
        (string phase, double gripper, bool carried, bool atB) = FakePhase(t);
        double payload = _fakePayloadKg + (carried ? _parameters.TaskSettings.PickPlace.BlockMassKg : 0.0);
        bool estimates = FakeClosed && _parameters.Controller == ControllerType.PayloadSignature;
        string head = FakeClosed ? FakeNames[(int)_parameters.Controller] : "Açık çevrim";
        return new Frame(
            TS: t,
            QRad: q,
            QDotRad: qDot,
            QRefRad: FakeClosed ? center : null,
            ErrorRad: FakeClosed ? error : null,
            MaxErrorRad: FakeClosed ? maxError : null,
            TauNm: tau,
            ToolPosM: joints[4],
            JointPosM: joints,
            PayloadKg: payload,
            EstimatedPayloadKg: estimates ? payload * (1.0 - Math.Exp(-t / 0.3)) : null,
            GainScale: !estimates ? null : _parameters.PayloadSignature.FuzzyEnabled ? 0.7 + 0.3 * Math.Cos(t) : 1.0,
            TaskPhase: phase,
            GripperOpening: gripper,
            PenDown: false,
            SceneObjects: FakePickPlace ? FakeScene(joints[4], q[0], carried, atB) : [],
            Collision: null,
            StatusText: $"SAHTE MOTOR · {head} · {(FakeFinished ? "süre doldu" : phase)}");
    }

    private (string Phase, double Gripper, bool Carried, bool AtB) FakePhase(double t)
    {
        if (!FakeClosed) return ("girişler uygulanıyor", 1.0, false, false);
        if (!FakePickPlace)
        {
            string phase = t < _fakeMoveStartS ? "bekliyor" : t < _fakeMoveStartS + _fakeMoveS ? "hedefe gidiyor" : "hedefte tutuyor";
            return (phase, 1.0, false, false);
        }
        double inTask = t - _parameters.TaskSettings.PickPlace.ApproachS;
        if (inTask < 0.0) return ("başlangıç noktasına gidiyor", 1.0, false, false);
        int leg = (int)(inTask / 7.4);
        double inLeg = inTask - leg * 7.4;
        bool toB = leg % 2 == 0;
        bool moved = false;
        foreach ((string phase, double s, double gripper, bool carried) in FakeLeg)
        {
            if (phase == "bırakıyor") moved = true;
            if (inLeg < s) return (phase, gripper, carried, moved == toB);
            inLeg -= s;
        }
        return ("bekliyor", 1.0, false, toB);
    }

    private SceneObject[] FakeScene(double[] tool, double yawRad, bool carried, bool atB)
    {
        double[] a = _parameters.TaskSettings.PickPlace.BlockStartXyM;
        double[] b = PickPlaceSettings.SpotA();
        b[1] = -b[1];
        double[] at = atB ? b : a;
        return
        [
            new("spotA", SceneObjectType.Spot, [a[0], a[1], 0.0], 0.0, 0.0, [0.05, 0.05, 0.0], false, "", null),
            new("spotB", SceneObjectType.Spot, [b[0], b[1], 0.0], 0.0, 0.0, [0.05, 0.05, 0.0], false, "", null),
            carried
                ? new("block1", SceneObjectType.Block, (double[])tool.Clone(), yawRad, 0.0, [0.025, 0.025, 0.025], true, "tutucuda", null)
                : new("block1", SceneObjectType.Block, [at[0], at[1], 0.0125], Math.Atan2(at[1], at[0]), 0.0, [0.025, 0.025, 0.025],
                    false, atB ? "masada, B alanında" : "masada, A alanında", null),
        ];
    }

    private static double[][] FakeJoints(double[] q)
    {
        double[] lengths = [0.13, 0.124, 0.126];
        double[] angles = [1.385 - q[1], -q[1] - q[2], -q[1] - q[2] - q[3]];
        var points = new double[5][];
        points[0] = [0.0, 0.0, 0.0];
        double r = 0.0, z = 0.0595;
        points[1] = [0.0, 0.0, z];
        for (int k = 0; k < 3; k++)
        {
            r += lengths[k] * Math.Cos(angles[k]);
            z += lengths[k] * Math.Sin(angles[k]);
            points[k + 2] = [r * Math.Cos(q[0]), r * Math.Sin(q[0]), z];
        }
        return points;
    }
}
