using RobotArm.Simulation.Controllers;
using RobotArm.Simulation.Dynamics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>Kapalı çevrim ayarlarından kontrolcüyü, görevi, algılayıcıyı ve kapalı çevrim simülatörünü kurar.</summary>
public static class ClosedLoopBuilder
{
    /// <summary>
    /// Kapalı çevrimi kurar. plant gerçek parametre ve gerçek yükle kurulmuş olmalıdır. Görev kurulamazsa
    /// (erişilemeyen hedef) null döner ve error nedeni verir. Kontrolcü ve kazançlar ayarların kopyasıyla kurulur.
    /// </summary>
    public static ClosedLoopSimulator Build(ClosedLoopSettings settings, ArmParameters parameters, double gravityMps2,
        double[] initialQ, OpenLoopSimulator plant, out string error)
    {
        IReferenceTask task = CreateTask(settings, parameters, initialQ, out error, gravityMps2);
        if (task == null)
            return null;
        JointSensor sensor = new JointSensor();
        sensor.Kind = settings.Sensor;
        sensor.CountsPerRevolution = settings.EncoderCounts;
        sensor.NoiseStdDevRad = settings.NoiseStdDevRad;
        sensor.Seed = settings.NoiseSeed;
        IController controller = CreateController(settings, parameters, gravityMps2);
        double payloadKg = plant.Payload.MassKg;
        if (settings.PickAndPlace)
            plant.Payload = new Payload(0.0);   // yüksüz başlar; yük PickTimeS'de kavranır
        ClosedLoopSimulator loop = new ClosedLoopSimulator(plant, controller, task, sensor, settings.Actuator, settings.SamplePeriodS);
        if (settings.PickAndPlace)
        {
            loop.PayloadSwitchTimeS = settings.PickTimeS;
            loop.SwitchedPayloadKg = payloadKg;
        }
        if (settings.PushEnabled)
            loop.PushTimeS = settings.PushTimeS;
        if (settings.Task == TaskKind.PickPlace || settings.Task == TaskKind.Basketball || settings.Task == TaskKind.BoxDrop
            || settings.Task == TaskKind.Obstacle || settings.Task == TaskKind.JamPacking || settings.Task == TaskKind.Stack)
        {
            loop.CarrySchedule = (ITaskStatus)task;
            loop.CarriedMassKg = settings.Task == TaskKind.Basketball ? settings.BallMassKg : settings.BlockMassKg;
            if (settings.TaskPayloadOracle && controller is IModelPayload && !(controller is IPayloadEstimator))
                loop.TaskPayloadModel = carried => new ArmDynamics(
                    new Payload(settings.EstimatedPayloadKg + carried).ApplyTo(ModelParameters(settings, parameters)), gravityMps2);
        }
        if (task is DoorTask door)
            DoorCoupling.Attach(plant, door);   // kapı her çözücü adımında kolla eşlenir
        return loop;
    }

    /// <summary>Kontrolcülerin açılır listede görünen adları, <see cref="ControllerKind"/> sırasıyla.</summary>
    public static string[] DisplayNames()
    {
        return new string[] { "PID (taban çizgisi)", "Hesaplanmış tork (CT)", "Süper-büküm kayan kip (STSMC)",
            "İleri beslemeli süper-büküm (FF-STSMC)", "PD + yerçekimi (PD+G)",
            "Yük imzalı süper-büküm (PS-STSMC)" };
    }

    /// <summary>Görevlerin açılır listede görünen adları, <see cref="TaskKind"/> sırasıyla.</summary>
    public static string[] TaskDisplayNames()
    {
        return new string[] { "Eklem basamağı", "Eklem uzayında beşinci derece", "Kartezyen hedef (ters kinematik)", "Çember izleme",
            "A→B taşıma (blok al-bırak)", "Şekil / yazı çizme", "Basket atışı",
            "Yüksekteki kutuya bırakma", "Engelden kaçınma (A→B)",
            "Blokları üst üste dizme", "Reçel paketleme (bant + koli)",
            "Restoran kapısı (aç, tut, kapat)" };
    }

    /// <summary>
    /// Kontrolcünün modelinin kol parametreleri: gerçek parametreler, model hatası deneyinin çarpanlarıyla (uzuv kütleleri
    /// ve eylemsizlikleri ModelMassScale, sürtünme ModelFrictionScale katı). Çarpanlar 1 ise parametrelerin kopyası.
    /// </summary>
    public static ArmParameters ModelParameters(ClosedLoopSettings settings, ArmParameters parameters)
    {
        ArmParameters m = parameters.Clone();
        double k = settings.ModelMassScale, f = settings.ModelFrictionScale;
        for (int i = 0; i < m.MassKg.Length; i++)
        {
            m.MassKg[i] *= k;
            m.IxxKgM2[i] *= k;
            m.IyyKgM2[i] *= k;
            m.IzzKgM2[i] *= k;
            m.IxzKgM2[i] *= k;
        }
        m.ViscousFrictionNmsPerRad *= f;
        m.CoulombFrictionNm *= f;
        return m;
    }

    // Seçilen kontrolcüyü kurar. Model tabanlı kontrolcüler kendi ArmDynamics nesnelerini tahmini yükle (ve model
    // hatası deneyinde çarpanlarla) kurar; gerçek yük ve gerçek parametreler tesiste kalır.
    private static IController CreateController(ClosedLoopSettings settings, ArmParameters parameters, double gravityMps2)
    {
        ArmParameters own = ModelParameters(settings, parameters);
        ArmDynamics model = new ArmDynamics(new Payload(settings.EstimatedPayloadKg).ApplyTo(own), gravityMps2);
        switch (settings.Controller)
        {
            case ControllerKind.Pid:
                return new PidController(settings.Pid.Clone(), parameters.TorqueLimitNm);
            case ControllerKind.SuperTwisting:
                return new SuperTwistingController(model, settings.SuperTwisting.Clone());
            case ControllerKind.FeedForwardSuperTwisting:
                return new FeedForwardStsmcController(model, settings.FeedForward.Clone());
            case ControllerKind.PayloadSignature:
                return new PayloadSignatureController(own, gravityMps2, settings.PayloadSignature.Clone(),
                    settings.EstimatedPayloadKg, settings.SamplePeriodS);
            case ControllerKind.PdGravity:
                PdGravityController pdg = new PdGravityController(model, settings.PdGravity.Clone());
                pdg.GravityFeedForward = settings.GravityFeedForward;
                return pdg;
            default:
                return new ComputedTorqueController(model, settings.ComputedTorque.Clone());
        }
    }

    /// <summary>
    /// Seçilen görevi kurar; kurulamazsa null döner ve error Türkçe nedeni verir. Yerçekimi (m/s²) yalnız basket
    /// atışında kullanılır (savurma süresi buna göre seçilir).
    /// </summary>
    public static IReferenceTask CreateTask(ClosedLoopSettings s, ArmParameters parameters, double[] initialQ, out string error,
        double gravityMps2 = 9.81)
    {
        SegmentPlan plan = PlanFor(s, out error);
        if (plan != null)
            return Checked(new SegmentPlanTask(parameters, initialQ, plan, s.PlanApproachS), out error);
        if (error.Length > 0)
            return null;
        switch (s.Task)
        {
            case TaskKind.JointStep:
                return new JointStepTask(initialQ, s.TargetQRad, s.StartTimeS);
            case TaskKind.Cartesian:
                return CartesianTask.Create(parameters, initialQ, s.CartesianTarget, s.PitchRad, s.ElbowUp,
                    s.StartTimeS, s.MotionDurationS, out error);
            case TaskKind.Circle:
                CircleTask circle = new CircleTask(parameters, initialQ, s.CircleCenter, s.CircleRadiusM, s.CirclePlane,
                    s.CirclePeriodS, s.PitchRad, s.ElbowUp, s.CircleApproachS, s.CircleRampS);
                error = circle.Validate();
                return error.Length == 0 ? circle : null;
            case TaskKind.Basketball:
                BasketballTask basket = new BasketballTask(parameters, initialQ, new Hoop(s.HoopDistanceM, s.HoopHeightM),
                    gravityMps2, s.PlanApproachS, s.BallMassKg);
                error = basket.Validate();
                return error.Length == 0 ? basket : null;
            case TaskKind.JamPacking:
                JamPackingTask jam = new JamPackingTask(parameters, initialQ, s.BeltSpeedMps, s.PlanApproachS);
                error = jam.Validate();
                return error.Length == 0 ? jam : null;
            case TaskKind.Door:
                return Checked(new DoorTask(parameters, initialQ, s.PlanApproachS, s.DoorAutoPressS, s.DoorCustomers), out error);
            default:
                return new QuinticTask(initialQ, s.TargetQRad, s.StartTimeS, s.MotionDurationS);
        }
    }

    /// <summary>
    /// Takım uzayı planıyla izlenen görevlerin planı (A→B taşıma, kule, engel, kutuya bırakma, çizim); diğer görevlerde
    /// null. Yazı çizilemiyorsa null döner ve error nedeni verir.
    /// </summary>
    public static SegmentPlan PlanFor(ClosedLoopSettings s, out string error)
    {
        error = "";
        switch (s.Task)
        {
            case TaskKind.PickPlace:
                return PickPlacePlan.Create(s.BlockStart());
            case TaskKind.Stack:
                return StackPlan.Create();
            case TaskKind.Obstacle:
                return ObstaclePlan.Create(s.ObstacleHeightM, s.AvoidObstacle);
            case TaskKind.BoxDrop:
                return BoxDropPlan.Create(BoxDropPlan.BoxAt(s.BoxPedestalM), s.BlockStart());
            case TaskKind.Drawing:
                return DrawingPlan.Create(s.DrawingShape, s.DrawingText, s.Sketch, out error);
            default:
                return null;
        }
    }

    /// <summary>
    /// Plan görevlerinin süresi, s: yaklaşma + bir tam tur (A→B taşımada A→B→A, çizimde bütün çizgiler; baskette
    /// atış ve topun uçup durması için 3 s; kutuda bloğun düşmesi için 1,5 s). Diğer görevlerde, yazı geçersizse veya
    /// pota erişilemiyorsa NaN.
    /// </summary>
    public static double PlanDurationS(ClosedLoopSettings s)
    {
        if (s.Task == TaskKind.Basketball)
        {
            BasketballTask b = new BasketballTask(ArmParameters.Default(), new double[4], new Hoop(s.HoopDistanceM, s.HoopHeightM), 9.81,
                s.PlanApproachS, s.BallMassKg);
            return b.ThrowStartS + b.ThrowS + 3.0;
        }
        if (s.Task == TaskKind.Door)
            return DoorTask.EstimatedRunS(s.PlanApproachS, s.DoorAutoPressS, s.DoorCustomers);
        if (s.Task == TaskKind.JamPacking)
            return new JamPackingTask(ArmParameters.Default(), new double[4], s.BeltSpeedMps, s.PlanApproachS).TotalS + 0.5;
        string error;
        SegmentPlan plan = PlanFor(s, out error);
        if (plan == null)
            return double.NaN;
        double settle = s.Task == TaskKind.BoxDrop ? 1.5 : s.Task == TaskKind.Stack || s.Task == TaskKind.Obstacle ? 0.5 : 0.0;
        return s.PlanApproachS + plan.TotalDurationS() + settle;
    }

    // Kapı görevini denetler: sorun yoksa görevi, varsa null döndürür ve nedeni error'a yazar.
    private static IReferenceTask Checked(DoorTask task, out string error)
    {
        error = task.Validate();
        return error.Length == 0 ? task : null;
    }

    // Plan görevini denetler: sorun yoksa görevi, varsa null döndürür ve nedeni error'a yazar.
    private static IReferenceTask Checked(SegmentPlanTask task, out string error)
    {
        error = task.Validate();
        return error.Length == 0 ? task : null;
    }
}
