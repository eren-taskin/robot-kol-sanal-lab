using System;
using RobotArm.Simulation.Dynamics;
using System.Collections.Generic;
using RobotArm.Simulation.Controllers;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Motor;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Örneklemeli kapalı çevrim: kontrolcü her Ts'de bir kez çalışır, komutu sıfırıncı dereceden tutucuyla (ZOH) Ts
/// boyunca sabit kalır, tesis (kol) bu arada seçilen ADD çözücüsüyle h adımlarıyla ilerler.
/// </summary>
/// <remarks>
/// Tesis olarak açık çevrim simülatörü kullanılır: her eklemin girişi sabit (Constant) bir sinyaldir ve kontrolcü
/// her örnekte yalnız bu sabitin değerini değiştirir. ZOH tam olarak budur. İdeal tork eyleyicisinde giriş N·m
/// (tork modu), motor eyleyicisinde V'tur (gerilim modu): tork Ts boyunca gerçek eklem hızıyla DC motor modelinden
/// hesaplanır, zıt EMK ve 12 V doyumu tesiste kalır. Ts, sabit adımlı çözücülerde h'nin tam katı olmalıdır
/// (ayar denetimi bunu bildirir); Dormand–Prince'te her Ts bir çıktı aralığıdır.
///
/// Motor eyleyicisi zıt EMK sönümüyle (b ≈ 0,85 N·m·s/rad) sistemi çok sertleştirir: hafif bilekte özdeğer
/// b/M ≈ 5600 1/s'dir. h = 0,5 ms'de RK4 tam kararlılık sınırında kalır (hλ ≈ −2,8) ve sahte bir denge noktasına
/// takılır; bu yüzden ayar denetimi motor eyleyicisinde h ≤ 0,2 ms ister.
///
/// Bir Step(): (1) algılayıcı ölçer, (2) görev referansı verir, (3) kontrolcü torku hesaplar, (4) motor seçiliyse
/// tork gerilime çevrilir, (5) tesis Ts kadar ilerler. Örneklere referans ve tork komutu eklenir.
/// </remarks>
public partial class ClosedLoopSimulator
{
    // Zaman karşılaştırmalarında kayan nokta payı, s: t = k·Ts toplamı tam 1,000 yerine 0,99999999 çıkabilir.
    private const double TimeToleranceS = 1e-9;

    private readonly IController controller;   // kontrolcü (kendi tahmini modeliyle)
    private IReferenceTask task;                // izlenen görev (web motorunda SetReference değiştirir)
    private readonly JointSensor sensor;
    private readonly ActuatorKind actuator;     // ideal tork veya motor
    private readonly DcMotor motor;
    private readonly double[] qMeasured = new double[4];
    private readonly double[] qdMeasured = new double[4];
    private double initialPayloadKg;            // (web motorunda SetPayload değiştirir) Reset'te tesise geri yüklenen (al-bırak öncesi) yük
    private double[] lastCommand = new double[4];

    /// <summary>Tesis: gerçek parametreler ve gerçek yükle kurulmuş açık çevrim simülatörü.</summary>
    public OpenLoopSimulator Plant { get; }

    /// <summary>Örnekleme süresi Ts, s.</summary>
    public double SamplePeriodS { get; }

    /// <summary>
    /// Al-bırak: gerçek yükün değiştiği an, s (varsayılan +∞ = değişmez). Bu andan sonraki ilk örnekte tesisin yükü
    /// <see cref="SwitchedPayloadKg"/> olur; kontrolcünün tahmini yükü aynı kalır.
    /// </summary>
    public double PayloadSwitchTimeS { get; set; } = double.PositiveInfinity;

    /// <summary>Al-bırak anından sonraki gerçek yük kütlesi, kg.</summary>
    public double SwitchedPayloadKg { get; set; }

    /// <summary>
    /// A→B taşıma: doluysa her örnekte tesisin yükü "ilk yük + (blok tutucudaysa blok kütlesi)" yapılır; blok
    /// bırakılınca yük eski hâline döner. Kontrolcünün tahmini yükü değişmez.
    /// </summary>
    public ITaskStatus CarrySchedule { get; set; }

    /// <summary>Taşınan bloğun kütlesi, kg (<see cref="CarrySchedule"/> ile kullanılır).</summary>
    public double CarriedMassKg { get; set; }

    /// <summary>
    /// "Görevden yük bilgisi (yalnız test)": doluysa tesisin yükü <see cref="CarrySchedule"/> ile değişince kontrolcünün
    /// modeli de bu işlevin verdiği modelle (argüman: o an taşınan kütle, kg) değiştirilir. Yalnız modeline yük yazılan
    /// kontrolcülerde (<see cref="IModelPayload"/>) kurulur; varsayılan null, kontrolcü yükü bilmez.
    /// </summary>
    public Func<double, ArmDynamics> TaskPayloadModel { get; set; }

    /// <summary>
    /// Otomatik dürtme anı, s (varsayılan +∞ = yok). Bu andan sonraki ilk örnekte kola varsayılan itme uygulanır;
    /// karşılaştırmada her kontrolcü aynı darbeyi aynı anda alır.
    /// </summary>
    public double PushTimeS { get; set; } = double.PositiveInfinity;

    private bool pushed;   // otomatik dürtme bu koşuda yapıldı mı

    /// <summary>İzlenen görev (durum etiketi ve 3B görünüm görevin aşamasını buradan okur).</summary>
    public IReferenceTask Task { get { return task; } }

    /// <summary>Kullanılan kontrolcü (koşu sırasında değiştirilebilen ayarlar için, ör. yerçekimi telafisi).</summary>
    public IController Controller { get { return controller; } }

    /// <summary>
    /// Kapalı çevrimi kurar. plant'in StepSizeS'i (h) önceden ayarlanmış olmalıdır; FrameTimeS burada Ts yapılır.
    /// Kurucu Reset çağırmaz; koşudan önce <see cref="Reset"/> çağrılmalıdır.
    /// </summary>
    public ClosedLoopSimulator(OpenLoopSimulator plant, IController controller, IReferenceTask task, JointSensor sensor,
        ActuatorKind actuator, double samplePeriodS)
    {
        Plant = plant;
        this.controller = controller;
        this.task = task;
        this.sensor = sensor;
        this.actuator = actuator;
        SamplePeriodS = samplePeriodS;
        motor = DcMotor.Xm430W350(plant.Parameters.GearRatio);
        initialPayloadKg = plant.Payload.MassKg;
    }

    /// <summary>Tesisi verilen durumdan başlatır; kontrolcüyü, algılayıcıyı ve tutulan komutu sıfırlar.</summary>
    public void Reset(ArmState initial)
    {
        Plant.Mode = actuator == ActuatorKind.Motor ? InputMode.Voltage : InputMode.Torque;
        for (int i = 0; i < 4; i++)
            Plant.Inputs[i] = new JointInput();   // sabit 0; Step her örnekte genliği yazar
        Plant.FrameTimeS = SamplePeriodS;
        Plant.Payload = new Payload(initialPayloadKg);
        if (TaskPayloadModel != null)
            ((IModelPayload)controller).ReplaceModel(TaskPayloadModel(0.0));
        Plant.Reset(initial);
        controller.Reset();
        sensor.Reset();
        lastCommand = new double[4];
        pushed = false;
    }

    /// <summary>Bir örnekleme süresi Ts kadar ilerler ve bu aralıktaki tesis örneklerini döndürür.</summary>
    public List<SimulationSample> Step()
    {
        double t = Plant.TimeS;
        if (t >= PayloadSwitchTimeS - TimeToleranceS && Plant.Payload.MassKg != SwitchedPayloadKg)
            Plant.ChangePayload(SwitchedPayloadKg);   // yük kavrandı
        if (CarrySchedule != null)
        {
            double carried = CarrySchedule.CarryingAt(t) ? CarriedMassKg : 0.0, want = initialPayloadKg + carried;
            if (Plant.Payload.MassKg != want)
            {
                Plant.ChangePayload(want);   // blok kavrandı veya bırakıldı
                if (TaskPayloadModel != null)
                    ((IModelPayload)controller).ReplaceModel(TaskPayloadModel(carried));
            }
        }
        if (!pushed && t >= PushTimeS - TimeToleranceS)
        {
            Plant.Disturbance.StartDefault(Plant.Parameters, Plant.State.Q, t);
            pushed = true;
        }
        sensor.Measure(t, Plant.State.Q, Plant.State.Qd, qMeasured, qdMeasured);
        JointReference r = task.At(t);
        double[] tau = controller.Compute(t, qMeasured, qdMeasured, r.Q, r.Qd, r.Qdd);
        for (int i = 0; i < 4; i++)
        {
            double u = actuator == ActuatorKind.Motor ? motor.VoltageFor(tau[i], qdMeasured[i]) : tau[i];
            Plant.Inputs[i].Amplitude = u;
        }
        lastCommand = (double[])tau.Clone();

        List<SimulationSample> samples = Plant.Step();
        for (int n = 0; n < samples.Count; n++)
            Annotate(samples[n]);
        return samples;
    }

    /// <summary>Şu anki durumun örneği (referans ve son tork komutuyla).</summary>
    public SimulationSample CurrentSample()
    {
        SimulationSample s = Plant.CurrentSample();
        Annotate(s);
        return s;
    }

    private void Annotate(SimulationSample s)
    {
        JointReference r = task.At(s.TimeS);
        s.QRef = r.Q;
        s.QdRef = r.Qd;
        s.TauCommand = (double[])lastCommand.Clone();
        if (controller is IPayloadEstimator estimator)
            s.EstimatedPayloadKg = estimator.EstimatedPayloadKg;
    }
}
