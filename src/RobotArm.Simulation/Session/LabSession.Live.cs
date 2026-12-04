using System.Collections.Generic;
using RobotArm.Simulation.Controllers;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Oturumun koşu sırasında değiştirilebilen ayarları ve canlı okumaları (LabSession.cs 250 satırı aşmasın diye
/// ayrı dosyadadır). Buradaki ayarlar Sıfırla gerektirmez, bir sonraki örnekte etki eder.
/// </summary>
public partial class LabSession
{
    /// <summary>
    /// PD + yerçekimi kontrolcüsünde ĝ(q) ileri beslemesi. Koşu sırasında değiştirilirse çalışan kontrolcüye hemen
    /// iletilir; diğer kontrolcüleri etkilemez (onların yerçekimi modeli kendi yasalarının parçasıdır).
    /// </summary>
    public bool GravityFeedForward
    {
        get { return Closed.GravityFeedForward; }
        set
        {
            Closed.GravityFeedForward = value;
            PdGravityController pdg = loop == null ? null : loop.Controller as PdGravityController;
            if (pdg != null)
                pdg.GravityFeedForward = value;
        }
    }

    /// <summary>Çalışan kontrolcü PD + yerçekimi mi (anahtarın etkili olup olmadığını arayüz buradan bilir).</summary>
    public bool UsesGravityToggle
    {
        get { return loop != null && loop.Controller is PdGravityController; }
    }

    /// <summary>Basket görevinde top (bırakılana dek tutucuda, sonra uçar); diğer görevlerde null.</summary>
    public BasketBall Ball { get; private set; }

    /// <summary>Kutuya bırakma görevinde blok (bırakılana dek tutucuda, sonra düşer); diğer görevlerde null.</summary>
    public DroppedBlock Dropped { get; private set; }

    /// <summary>Kule görevinde blokların durumu; diğer görevlerde null.</summary>
    public StackState Stack { get; private set; }

    private bool dropCarrying;   // önceki örnekte blok tutucuda mıydı (bırakma anını yakalamak için)

    // Reset'in son adımı: geçmişi ilk örnekle başlatır ve basket görevindeyse topu tutucuya koyar.
    private void StartHistory(SimulationSample first)
    {
        History.Add(first);
        BasketballTask basket = loop == null ? null : loop.Task as BasketballTask;
        Ball = basket == null ? null : new BasketBall(basket.Hoop, simulator.Environment.GravityMps2, Closed.BallMassKg);
        lastArmPoints = null;
        DropBox box = loop != null ? TaskGeometry.DropBox(Closed) : null;
        Dropped = box == null ? null : new DroppedBlock(box, simulator.Environment.GravityMps2);
        dropCarrying = false;
        Stack = loop != null && Closed.Task == TaskKind.Stack ? new StackState(StackPlan.Create(), Closed.PlanApproachS, simulator.Parameters,
            simulator.Environment.GravityMps2) : null;   // web: devrilen blok yerçekimiyle düşer (StackState)
        StartJam();
        StartCollisions();
        UpdateBall(History);
        UpdateDrop(History);
    }

    // Advance'in son adımı: yeni örnekleri geçmişe ekler ve topu bu örneklerle ilerletir.
    private void AfterAdvance(List<SimulationSample> fresh)
    {
        History.AddRange(fresh);
        UpdateBall(fresh);
        UpdateDrop(fresh);
        if (Stack != null)
            Stack.Update(fresh, TaskStatus);
        UpdateJam(fresh);
        UpdateCollisions(fresh);
    }

    // Blok tutucudayken izlenir; tutucudan çıktığı ilk örnekte (bırakma anı) gerçek blok merkezi ve uç hızıyla
    // bırakılır, sonra örnek zamanlarına kadar düşürülür.
    private void UpdateDrop(List<SimulationSample> samples)
    {
        ITaskStatus status = TaskStatus;
        for (int n = 0; Dropped != null && status != null && n < samples.Count; n++)
        {
            SimulationSample s = samples[n];
            bool carrying = status.CarryingAt(s.TimeS);
            if (Dropped.Released)
                Dropped.AdvanceTo(s.TimeS);
            else if (dropCarrying && !carrying)
            {
                Frame3 tool = LinkFrames.Compute(simulator.Parameters, s.Q)[4];
                Point3 v = ForwardKinematics.ToolVelocity(simulator.Parameters, s.Q, s.Qd);
                Dropped.Release(tool.Apply(PickPlacePlan.LowZM - DroppedBlock.HalfM, 0.0, 0.0), v.X, v.Y, v.Z, s.TimeS);
            }
            dropCarrying = carrying;
        }
    }

    private Point3[] lastArmPoints;   // topun kola çarpmasında kolun hızı için bir önceki örneğin pozu
    private double lastArmTimeS;

    // Top bırakma anına kadar uç noktasında tutulur; bırakma anındaki ilk örnekte gerçek uç konumu ve hızıyla
    // (v = J q̇, simülasyonun kendi q ve q̇'sı) fırlatılır, sonra örnek zamanlarına kadar uçurulur.
    private void UpdateBall(List<SimulationSample> samples)
    {
        BasketballTask basket = loop == null ? null : loop.Task as BasketballTask;
        for (int n = 0; Ball != null && n < samples.Count; n++)
        {
            SimulationSample s = samples[n];
            Point3 tool = new Point3(s.ToolX, s.ToolY, s.ToolZ);
            if (Ball.Released)
            {
                Ball.AdvanceTo(s.TimeS);
                Point3[] arm = ForwardKinematics.JointPositions(simulator.Parameters, s.Q);
                Ball.CollideArm(arm, lastArmPoints, s.TimeS - lastArmTimeS);
                lastArmPoints = arm;
                lastArmTimeS = s.TimeS;
            }
            else if (s.TimeS >= basket.ReleaseTimeS - 1e-9)
            {
                Point3 v = ForwardKinematics.ToolVelocity(simulator.Parameters, s.Q, s.Qd);
                Ball.Launch(tool, v.X, v.Y, v.Z, s.TimeS);
                lastArmPoints = ForwardKinematics.JointPositions(simulator.Parameters, s.Q);
                lastArmTimeS = s.TimeS;
            }
            else
                Ball.Hold(tool, s.TimeS);
        }
    }

    /// <summary>Kola dışarıdan uygulanan itme (son itmenin kuvveti ve yeri, okun çizimi için).</summary>
    public Disturbance Disturbance { get { return simulator.Disturbance; } }

    /// <summary>
    /// Kolu şu anda dürter: uç noktasına 0,1 s boyunca yandan ve aşağıdan 1,5'er N'luk kuvvet. Koşu sırasında
    /// çağrılır, Sıfırla gerekmez; kontrolcü itmeyi ölçemez, yalnız etkisini (hatayı) görür.
    /// </summary>
    public void Push()
    {
        simulator.Disturbance.StartDefault(simulator.Parameters, simulator.State.Q, TimeS);
    }

    /// <summary>Görevin aşama bilgisi (A→B taşıma ve çizim görevlerinde); açık çevrimde ve diğer görevlerde null.</summary>
    public ITaskStatus TaskStatus
    {
        get { return Jam != null ? Jam : loop == null ? null : loop.Task as ITaskStatus; }
    }

    /// <summary>Kolun şu anki uzuv çerçeveleri (taban, omuz, dirsek, bilek, takım); 3B görünüm parçaları buna oturtur.</summary>
    public Frame3[] CurrentLinkFrames()
    {
        return LinkFrames.Compute(simulator.Parameters, simulator.State.Q);
    }

    /// <summary>Şu anın canlı okumaları ve durum etiketi.</summary>
    public LiveReadout Readout()
    {
        SimulationSample last = History[History.Count - 1];
        ITaskStatus status = TaskStatus;
        LiveReadout r = new LiveReadout();
        r.TimeS = TimeS;
        r.Tool = new Point3(last.ToolX, last.ToolY, last.ToolZ);
        if (last.QRef != null)
            r.ShoulderErrorRad = last.QRef[1] - last.Q[1];
        r.ShoulderTorqueNm = last.Tau[1];
        r.Phase = status != null ? status.PhaseAt(TimeS) : LiveReadout.SimplePhase(this, TimeS);
        r.GripperOpening = status != null ? status.GripperOpeningAt(TimeS) : 1.0;
        Frame3 toolFrame = CurrentLinkFrames()[4];
        r.PlaceBlock(status, toolFrame, simulator.State.Q[0], TimeS);
        r.PlaceBallAndPen(Ball, ClosedLoop && Closed.Task == TaskKind.Drawing ? toolFrame : null);
        r.PlaceDropped(Dropped);
        PlaceJars(r, toolFrame);
        r.PlaceDoor(DoorTask, TimeS);
        PlaceEstimate(r);
        if (Stack != null)
        {
            r.Blocks = (Point3[])Stack.Centers.Clone();
            r.BlockText = Stack.Describe();
        }
        CollisionHit shown = Collision ?? FirstCollision;   // çarpışma bitse de ilk çarpışmanın yeri işaretli kalır
        if (shown != null)
        {
            r.CollisionText = shown.Describe();
            r.CollisionAt = shown.At;
        }
        if (Disturbance.VisibleAt(TimeS))
        {
            r.PushAt = Disturbance.At;
            r.PushForce = Disturbance.Force;
        }
        SetStatus(r);
        return r;
    }

    // Durum etiketi: hata veya şu anki çarpışma → kırmızı, başta veya süre dolunca → gri, önceki çarpışma ya da PD+G'de
    // kapalı ileri besleme → turuncu, yoksa yeşil. Önceki çarpışma notu koşu bitse de yazılır.
    private void SetStatus(LiveReadout r)
    {
        string head = ClosedLoop ? LiveReadout.ShortControllerNames[(int)Closed.Controller] : "Açık çevrim";
        if (UsesGravityToggle)
            head += GravityFeedForward ? " · yerçekimi ileri besleme açık" : " · yerçekimi ileri besleme kapalı";
        string note = FirstCollision == null ? "" : " · çarpıştı: " + FirstCollision.Describe()
            + " (t = " + FirstCollisionTimeS.ToString("0.00", System.Globalization.CultureInfo.CurrentCulture) + " s)";
        if (IsStopped)
        {
            r.Status = StatusKind.Fault;
            r.StatusText = StatusMessage;
        }
        else if (IsFinished || IsAtStart)
        {
            r.Status = FirstCollision != null ? StatusKind.Warn : StatusKind.Idle;
            r.StatusText = (IsFinished ? "Süre doldu · " : "Hazır · ") + head + note;
        }
        else if (Collision != null)
        {
            r.Status = StatusKind.Fault;   // çarpışma koşuyu durdurmaz ama kırmızıyla gösterilir
            r.StatusText = head + " · ÇARPIŞMA: " + Collision.Describe();
        }
        else if (FirstCollision != null)
        {
            r.Status = StatusKind.Warn;
            r.StatusText = head + " · " + r.Phase + note;
        }
        else
        {
            r.Status = UsesGravityToggle && !GravityFeedForward ? StatusKind.Warn : StatusKind.Good;
            r.StatusText = head + " · " + r.Phase + (Disturbance.ActiveAt(TimeS) ? " · kola dürtüldü" : "");
        }
    }
}
