#nullable enable
using System;

namespace RobotArm.Simulation;

// GEÇİCİ, SAHTE MOTOR. YALNIZCA GELİŞTİRME İÇİN.
// Eklem açılarını sinüsle değiştirir ki Alper (Api) ve Hasan Ata (Web) gerçek motoru beklemeden çalışabilsin.
// Burada fizik, kontrolcü ve çözücü YOKTUR; tork, hata ve kestirim değerleri uydurmadır. Kol geometrisi de kabadır,
// yalnız çizilebilir bir şekil versin diye vardır. Eren gerçek çekirdeği bağlayınca bu dosya silinecek.
public sealed partial class RobotArmEngine
{
    private static readonly string[] FakeNames = ["PID", "CT", "STSMC", "FF-STSMC", "PD+G", "PS-STSMC"];

    private long _fakeFrame;
    private double _fakePayloadKg;
    private double[] _fakeCenterRad = [];

    private bool FakeClosed => _parameters.LoopMode == LoopMode.ClosedLoop;

    private double FakeTimeS => Math.Min(_fakeFrame * _parameters.OutputIntervalS, _parameters.DurationS);

    private bool FakeFinished => FakeTimeS >= _parameters.DurationS - 1e-9;

    private void FakeBuild()
    {
        _fakePayloadKg = _parameters.PayloadKg;
        _fakeCenterRad = (double[])_parameters.Q0Rad.Clone();
        if (FakeClosed) FakeApplyReference(_parameters.Reference);
    }

    private void FakeAdvance() => _fakeFrame++;

    private void FakeApplyPayload(double payloadKg) => _fakePayloadKg = payloadKg;

    // Eklem hedefi sinüsün merkezini taşır; Kartezyen hedef ters kinematik ister, sahte modda yok sayılır.
    private void FakeApplyReference(ReferenceSettings reference)
    {
        if (reference.Type != ReferenceType.Cartesian)
            _fakeCenterRad = (double[])reference.TargetQRad.Clone();
    }

    private Frame FakeSnapshot()
    {
        double t = FakeTimeS;
        var q = new double[4];
        var qDot = new double[4];
        var qRef = new double[4];
        var error = new double[4];
        var tau = new double[4];
        double maxError = 0.0;
        for (int i = 0; i < 4; i++)
        {
            double w = 2.0 * Math.PI * 0.2 * (i + 1);
            qRef[i] = _fakeCenterRad[i];
            q[i] = _fakeCenterRad[i] + 0.2 * Math.Sin(w * t);
            qDot[i] = 0.2 * w * Math.Cos(w * t);
            error[i] = qRef[i] - q[i];
            tau[i] = 0.5 * Math.Sin(w * t) + _fakePayloadKg;
            maxError = Math.Max(maxError, Math.Abs(error[i]));
        }
        double[][] joints = FakeJoints(q);
        bool estimates = FakeClosed && _parameters.Controller == ControllerType.PayloadSignature;
        string head = FakeClosed ? FakeNames[(int)_parameters.Controller] : "Açık çevrim";
        return new Frame(
            t, q, qDot,
            FakeClosed ? qRef : null,
            FakeClosed ? error : null,
            FakeClosed ? maxError : null,
            tau, joints[4], joints, _fakePayloadKg,
            estimates ? _fakePayloadKg * (1.0 - Math.Exp(-t / 0.3)) : null,
            !estimates ? null : _parameters.PayloadSignature.FuzzyEnabled ? 0.7 + 0.3 * Math.Cos(t) : 1.0,
            $"SAHTE MOTOR · {head} · {(FakeFinished ? "süre doldu" : "çalışıyor")}");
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
