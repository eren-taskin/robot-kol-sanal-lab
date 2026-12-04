#nullable enable
using RobotArm.Simulation.Controllers;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using CoreTaskKind = RobotArm.Simulation.Session.TaskKind;

namespace RobotArm.Simulation;

/// <summary>
/// Sözleşmenin parametrelerini (RobotArmParameters) eski çekirdeğin oturumuna (LabSession) yazar: WinForms'ta formun
/// sayfalarının Sıfırla'da yaptığının aynısı. Oturum kendi varsayılanlarıyla kurulur, yalnız sözleşmede bulunan alanlar
/// üzerine yazılır; sözleşmede olmayan eski ayarlar (model hatası çarpanları, al-bırak anı, otomatik dürtme …) eski
/// varsayılanında kalır. Enum'lar sözleşmede eskileriyle aynı sıradadır, bu yüzden sayı üzerinden çevrilir.
/// </summary>
internal static class SessionBuilder
{
    /// <summary>Parametrelerden bir oturum kurar. Reset çağrılmaz; çağıran Validate ya da Reset çağırır.</summary>
    public static LabSession Create(RobotArmParameters p)
    {
        var s = new LabSession();
        s.Parameters = ArmParameters.Default();
        s.Environment = p.Environment == EnvironmentType.Custom
            ? new GravityEnvironment("Özel", p.CustomGravityMps2)
            : GravityEnvironment.Presets()[(int)p.Environment];
        s.Payload = new Payload(p.PayloadKg);
        s.Solver = (SolverKind)(int)p.Solver;
        s.StepSizeS = p.StepS;
        s.RelativeTolerance = p.RelativeTolerance;
        s.AbsoluteTolerance = p.AbsoluteTolerance;
        s.Mode = (InputMode)(int)p.InputType;
        if (p.Inputs != null && p.Inputs.Length == 4)
            for (int i = 0; i < 4; i++)
                if (p.Inputs[i] != null) s.Inputs[i] = Input(p.Inputs[i]);
        s.InitialQRad = (double[])p.Q0Rad.Clone();
        s.InitialQdRadPerS = (double[])p.QDot0RadPerS.Clone();
        s.ClosedLoop = p.LoopMode == LoopMode.ClosedLoop;
        if (s.ClosedLoop) s.Closed = Closed(p);
        s.DurationS = p.DurationS;
        s.SpeedFactor = 1.0; // motor saat bilmez; oynatma hızı hub'ın işidir
        return s;
    }

    private static JointInput Input(JointSignal u)
    {
        var j = new JointInput();
        j.Shape = (InputShape)(int)u.Shape;
        j.Amplitude = u.AmplitudeNmOrV;
        j.StepTimeS = u.StepTimeS;
        j.FrequencyHz = u.FrequencyHz;
        return j;
    }

    // Kapalı çevrim ayarları. Yalnız seçilen kontrolcünün kazançları yazılır (öbürleri denetlenmez, boş olabilir).
    private static ClosedLoopSettings Closed(RobotArmParameters p)
    {
        var c = new ClosedLoopSettings();
        c.Controller = (ControllerKind)(int)p.Controller;
        Gains(p, c);
        c.EstimatedPayloadKg = p.EstimatedPayloadKg;
        c.SamplePeriodS = p.SampleTimeS;
        if (p.Sensor != null)
        {
            c.Sensor = (SensorKind)(int)p.Sensor.Type;
            c.EncoderCounts = p.Sensor.EncoderCountsPerRev;
            c.NoiseStdDevRad = p.Sensor.NoiseStdRad;
            c.NoiseSeed = p.Sensor.NoiseSeed;
        }
        c.Actuator = (ActuatorKind)(int)p.Actuator;
        c.Task = (CoreTaskKind)(int)p.TaskKind;
        ReferenceSettings? r = p.Reference;
        if (r != null)
        {
            if (r.TargetQRad != null && r.TargetQRad.Length == 4) c.TargetQRad = (double[])r.TargetQRad.Clone();
            if (r.TargetPosM != null && r.TargetPosM.Length == 3) c.CartesianTarget = new Point3(r.TargetPosM[0], r.TargetPosM[1], r.TargetPosM[2]);
            c.PitchRad = r.PitchRad;
            c.ElbowUp = r.ElbowUp;
            c.StartTimeS = r.StartTimeS;
            c.MotionDurationS = r.MotionDurationS;
        }
        PickPlaceSettings? pick = p.TaskSettings?.PickPlace;
        if (p.TaskKind == Contract.TaskKind.PickPlace && pick != null)
        {
            c.BlockMassKg = pick.BlockMassKg;
            if (pick.BlockStartXyM != null && pick.BlockStartXyM.Length == 2)
            {
                c.BlockStartXM = pick.BlockStartXyM[0];
                c.BlockStartYM = pick.BlockStartXyM[1];
            }
            c.PlanApproachS = pick.ApproachS;
        }
        return c;
    }

    private static void Gains(RobotArmParameters p, ClosedLoopSettings c)
    {
        switch (p.Controller)
        {
            case ControllerType.Pid when p.Pid != null:
                c.Pid.Kp = Copy(p.Pid.KpNmPerRad);
                c.Pid.Ki = Copy(p.Pid.KiNmPerRadS);
                c.Pid.Kd = Copy(p.Pid.KdNmSPerRad);
                break;
            case ControllerType.ComputedTorque when p.ComputedTorque != null:
                c.ComputedTorque.Kp = Copy(p.ComputedTorque.KpPerS2);
                c.ComputedTorque.Kd = Copy(p.ComputedTorque.KdPerS);
                c.ComputedTorque.PredictHalfSample = p.ComputedTorque.PredictHalfSample;
                break;
            case ControllerType.SuperTwisting when p.SuperTwisting != null:
                SuperTwisting(p.SuperTwisting, c.SuperTwisting);
                break;
            case ControllerType.FeedForwardSuperTwisting when p.FeedForwardSuperTwisting != null:
                SuperTwisting(p.FeedForwardSuperTwisting, c.FeedForward);
                break;
            case ControllerType.PdGravity when p.PdGravity != null:
                c.PdGravity.Kp = Copy(p.PdGravity.KpNmPerRad);
                c.PdGravity.Kd = Copy(p.PdGravity.KdNmSPerRad);
                c.GravityFeedForward = p.PdGravity.GravityFeedForward;
                break;
            case ControllerType.PayloadSignature when p.PayloadSignature != null:
                PayloadSignatureSettings g = p.PayloadSignature;
                PayloadSignatureGains k = c.PayloadSignature;
                k.Lambda = Copy(g.LambdaPerS);
                k.K1 = Copy(g.K1);
                k.K2 = Copy(g.K2RadPerS3);
                k.RiseTimeS = g.RiseTimeS;
                k.FallTimeS = g.FallTimeS;
                k.FilterTimeS = g.FilterTimeS;
                k.MaxPayloadKg = g.MaxPayloadKg;
                k.MinSignature = g.MinSignatureNmPerKg;
                k.StartAtMax = g.StartAtMax;
                k.FuzzyEnabled = g.FuzzyEnabled;
                k.BumplessTransfer = g.BumplessTransfer;
                break;
        }
    }

    private static void SuperTwisting(SuperTwistingSettings from, SuperTwistingGains to)
    {
        to.Lambda = Copy(from.LambdaPerS);
        to.K1 = Copy(from.K1);
        to.K2 = Copy(from.K2RadPerS3);
        to.PredictHalfSample = from.PredictHalfSample;
    }

    private static double[] Copy(double[] values) => (double[])values.Clone();
}
