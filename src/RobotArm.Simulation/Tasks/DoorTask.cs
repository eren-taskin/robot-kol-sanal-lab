using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Restoran kapısı görevi. Kol önce kapının yanındaki bekleme noktasına geçer ve müşteri bekler. Müşteri zile
/// basınca (arayüzdeki düğme veya otomatik zil anı) tutamağa uzanır, kavrar, kapıyı 90° açar ve müşterilerin hepsi
/// kapı bölgesini geçene dek açık tutar; sonra kapıyı kapatır, tutamağı bırakır ve bekleme noktasına döner. Yeni
/// bir zil yeni bir döngü başlatır.
/// </summary>
/// <remarks>
/// Referans her an takım noktasının olması gereken yerden ters kinematikle bulunur; q̇_ref ve q̈_ref merkezî farkla
/// (CircleTask'taki yöntem). Olaya bağlı anlar (döngü başı, kapama başı) <see cref="Update"/> içinde, kolun
/// çözücü adımı başında bir kez kilitlenir; At(t) bu anlara göre saf bir fonksiyondur. Kapama referansı sıfır
/// hızla başladığı için kilitleme anında referans sıçramaz.
/// </remarks>
public partial class DoorTask : IReferenceTask, ITaskStatus
{
    private const double DerivativeStepS = 1e-4;
    private const int ValidationStepsPerDegree = 1;

    private readonly ArmParameters parameters;
    private readonly QuinticTask approach;
    private readonly double approachS;
    private readonly double autoPressS;   // otomatik zil anı, s; negatifse yalnız arayüzden basılır
    private readonly int customerCount;
    private double[] lastQ;
    private double pressS = double.NaN;         // zile basılan an
    private double cycleStartS = double.NaN;    // döngünün (uzanmanın) başladığı an
    private double closeStartS = double.NaN;    // kapamanın başladığı an
    private bool autoPressed;
    private bool graspTried;

    /// <summary>Kapı (fizik).</summary>
    public SwingDoor Door { get; } = new SwingDoor();

    /// <summary>Zile basan müşteriler.</summary>
    public CustomerGroup Customers { get; } = new CustomerGroup();

    /// <summary>Tamamlanan açma-kapama döngüsü sayısı.</summary>
    public int CompletedCycles { get; private set; }

    /// <summary>Görevi kurar: kol başlangıç açılarından bekleme noktasına approachS saniyede geçer.</summary>
    public DoorTask(ArmParameters parameters, double[] start, double approachS, double autoPressS, int customerCount)
    {
        this.parameters = parameters;
        this.approachS = approachS;
        this.autoPressS = autoPressS;
        this.customerCount = customerCount;
        lastQ = (double[])start.Clone();
        double[] home = Solve(DoorPlan.Home());
        approach = new QuinticTask(start, home ?? start, 0.0, approachS);
    }

    /// <summary>Zil: kol beklerken (veya bekleme noktasına giderken) basılırsa kabul edilir ve müşteriler gelir.</summary>
    public bool Press(double t)
    {
        if (!double.IsNaN(pressS) || !double.IsNaN(cycleStartS))
            return false;
        pressS = t;
        Customers.Arrive(customerCount);
        return true;
    }

    /// <summary>Zil basılmış ve döngü henüz kapamaya geçmemiş mi (zil lambası yanar).</summary>
    public bool ButtonLitAt(double t)
    {
        return !double.IsNaN(pressS) && (double.IsNaN(closeStartS) || t < closeStartS);
    }

    /// <summary>
    /// Kolun çözücü adımı başında çağrılır (t: adımın başı, tool: takım noktası). Zili, kavramayı, kapamanın
    /// başlamasını, bırakmayı ve döngü sonunu kilitler.
    /// </summary>
    public void Update(double t, Point3 tool)
    {
        if (autoPressS >= 0.0 && !autoPressed && t >= autoPressS - 1e-9)
        {
            autoPressed = true;
            Press(t);
        }
        if (double.IsNaN(cycleStartS) && !double.IsNaN(pressS) && t >= Math.Max(pressS, approachS) - 1e-9)
            cycleStartS = Math.Max(pressS, approachS);
        if (double.IsNaN(cycleStartS))
            return;
        double u = t - cycleStartS;
        if (!graspTried && u >= DoorPlan.GripEndS)
        {
            graspTried = true;
            Door.TryGrasp(tool);
        }
        if (double.IsNaN(closeStartS) && u >= DoorPlan.OpenEndS + DoorPlan.MinHoldS && ReadyToClose())
            closeStartS = t;
        if (!double.IsNaN(closeStartS))
            AfterClose(t - closeStartS);
    }

    /// <summary>t anındaki eklem referansı.</summary>
    public JointReference At(double t)
    {
        if (t < approachS)
            return approach.At(t);
        double d = DerivativeStepS;
        double[] qm = JointsAt(t - d), q0 = JointsAt(t), qp = JointsAt(t + d);
        JointReference r = new JointReference();
        for (int i = 0; i < 4; i++)
        {
            r.Q[i] = q0[i];
            r.Qd[i] = (qp[i] - qm[i]) / (2.0 * d);
            r.Qdd[i] = (qp[i] - 2.0 * q0[i] + qm[i]) / (d * d);
        }
        return r;
    }

    /// <summary>t anında takım noktasının olması gereken yer, m (yaklaşma bittikten sonra).</summary>
    public Point3 PointAt(double t)
    {
        if (double.IsNaN(cycleStartS) || t < cycleStartS)
            return DoorPlan.Home();
        double u = t - cycleStartS;
        if (u < DoorPlan.ReachS)
            return DoorPlan.Between(DoorPlan.Home(), DoorPlan.PreGrasp(), u / DoorPlan.ReachS);
        if (u < DoorPlan.ReachS + DoorPlan.InsertS)
            return DoorPlan.Between(DoorPlan.PreGrasp(), DoorPlan.Grasp(), (u - DoorPlan.ReachS) / DoorPlan.InsertS);
        double w = double.IsNaN(closeStartS) ? -1.0 : t - closeStartS - DoorPlan.CloseS - DoorPlan.ReleaseS;
        if (w < 0.0)
            return SwingDoor.HandleAt(ReferenceAngleAt(t));   // kavrama, açma, açık tutma, kapama ve bırakma
        if (w < DoorPlan.WithdrawS)
            return DoorPlan.Between(DoorPlan.Grasp(), DoorPlan.PreGrasp(), w / DoorPlan.WithdrawS);
        return DoorPlan.Between(DoorPlan.PreGrasp(), DoorPlan.Home(), (w - DoorPlan.WithdrawS) / DoorPlan.ReturnS);
    }

    /// <summary>
    /// Kapı açısının referansı, rad: kavramaya dek 0, açarken 0 → 90°, açık tutarken 90°, kaparken 90° → 0.
    /// Kapama bittikten sonra 0'da kalır.
    /// </summary>
    public double ReferenceAngleAt(double t)
    {
        if (double.IsNaN(cycleStartS) || t < cycleStartS + DoorPlan.GripEndS)
            return 0.0;
        double u = t - cycleStartS - DoorPlan.GripEndS;
        if (double.IsNaN(closeStartS) || t < closeStartS)
            return DoorPlan.OpenAngleRad * SegmentPlan.Smooth(Math.Min(1.0, u / DoorPlan.OpenS));
        double v = (t - closeStartS) / DoorPlan.CloseS;
        return DoorPlan.OpenAngleRad * (1.0 - SegmentPlan.Smooth(Math.Min(1.0, v)));
    }

    /// <summary>
    /// Bütün noktaların (bekleme, yaklaşma, kavrama ve 0°–90° yayı her derecede) eklem sınırları içinde ve tam
    /// gerilmeye %2'den fazla yaklaşmadan erişilebildiğini denetler; sorun yoksa boş metin döner.
    /// </summary>
    public string Validate()
    {
        if (customerCount < 1 || customerCount > CustomerGroup.MaxCount)
            return "Müşteri sayısı 1 ile " + CustomerGroup.MaxCount + " arasında olmalıdır.";
        if (!Reachable(DoorPlan.Home()) || !Reachable(DoorPlan.PreGrasp()))
            return "Kapının yanındaki bekleme noktasına erişilemiyor.";
        int n = (int)Math.Round(DoorPlan.OpenAngleRad * 180.0 / Math.PI) * ValidationStepsPerDegree;
        for (int k = 0; k <= n; k++)
        {
            if (!Reachable(SwingDoor.HandleAt(DoorPlan.OpenAngleRad * k / n)))
                return "Kapı tutamağının yayı " + (k / ValidationStepsPerDegree) + "° açıda erişim alanının veya eklem sınırlarının dışında.";
        }
        return "";
    }

    // Kapama başlayabilir mi: kavrama yoksa (kaçtı veya tutulamadı) beklemeden, varsa bütün müşteriler geçince.
    private bool ReadyToClose()
    {
        if (Customers.AnyInDoorZone())
            return false;
        return !Door.Grasped || Customers.AllPassed();
    }

    // Kapamanın başından v saniye sonra: tutamağı bırakma ve döngü sonu.
    private void AfterClose(double v)
    {
        if (Door.Grasped && v >= DoorPlan.CloseS + 0.5 * DoorPlan.ReleaseS)
            Door.Release();   // parmaklar yarı açılınca çubuk serbest kalır
        if (v >= DoorPlan.AfterCloseS)
        {
            CompletedCycles++;
            pressS = double.NaN;
            cycleStartS = double.NaN;
            closeStartS = double.NaN;
            graspTried = false;
        }
    }

    private double[] JointsAt(double t)
    {
        double[] q = Solve(PointAt(t));
        if (q != null)
            lastQ = q;
        return lastQ;
    }

    private double[] Solve(Point3 p)
    {
        IkResult ik = InverseKinematics.Solve(parameters, p.X, p.Y, p.Z, DoorPlan.PitchRad, true, true);
        return ik.Success ? ik.Q : null;
    }

    // Erişilebilir mi: ters kinematik sınırlar içinde çözülür ve bilek eklem 2'ye en çok 0,98 (L2 + L3) uzaktadır.
    private bool Reachable(Point3 p)
    {
        if (Solve(p) == null)
            return false;
        double r = Math.Sqrt(p.X * p.X + p.Y * p.Y);
        double u = r - parameters.L4M * Math.Cos(DoorPlan.PitchRad);
        double w = p.Z - parameters.D1M + parameters.L4M * Math.Sin(DoorPlan.PitchRad);
        return Math.Sqrt(u * u + w * w) <= 0.98 * (parameters.L2M + parameters.L3M);
    }
}
