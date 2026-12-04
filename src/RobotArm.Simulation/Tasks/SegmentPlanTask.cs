using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Bir <see cref="SegmentPlan"/>'ı izleyen görev: önce başlangıç açılarından planın başlangıç noktasına eklem
/// uzayında beşinci derece yaklaşma (süre Ta), sonra parçalar sırayla. Her an takım noktası ters kinematikle eklem
/// açısına çevrilir; q̇_ref ve q̈_ref bu açıların merkezî farkıyla bulunur (CircleTask'taki yöntem).
/// Aşama adı, tutucu açıklığı, blok ve kalem bilgisi <see cref="ITaskStatus"/> ile verilir.
/// </summary>
public class SegmentPlanTask : IReferenceTask, ITaskStatus
{
    private const double DerivativeStepS = 1e-4;
    private const int ValidationPointsPerSegment = 24;

    private readonly ArmParameters parameters;
    private readonly SegmentPlan plan;
    private readonly double approachS;
    private readonly double[] segmentStartS;   // her parçanın plan içindeki başlama anı, s
    private readonly Point3[] blockRest;       // her parçanın başında bloğun masadaki yeri
    private readonly string[] blockPlace;      // ... ve o yerin adı
    private readonly QuinticTask approach;
    private readonly double cycleS;
    private double[] lastQ;   // ters kinematik bir an başarısız olursa son iyi çözüm tutulur

    /// <summary>Görevi kurar. Erişilemeyen noktaları <see cref="Validate"/> bildirir.</summary>
    public SegmentPlanTask(ArmParameters parameters, double[] start, SegmentPlan plan, double approachS)
    {
        this.parameters = parameters;
        this.plan = plan;
        this.approachS = approachS;
        int n = plan.Segments.Count;
        segmentStartS = new double[n];
        blockRest = new Point3[n];
        blockPlace = new string[n];
        double t = 0.0;
        Point3 rest = plan.BlockStart;
        string place = plan.BlockStartPlace;
        for (int k = 0; k < n; k++)
        {
            PlanSegment s = plan.Segments[k];
            segmentStartS[k] = t;
            blockRest[k] = rest;
            blockPlace[k] = place;
            t += s.DurationS;
            if (s.Carrying && (k + 1 == n || !plan.Segments[k + 1].Carrying))
            {
                rest = new Point3(s.End.X, s.End.Y, 0.0);   // blok bu parçanın sonunda masaya bırakılır
                place = s.Place;
            }
        }
        cycleS = t;
        lastQ = (double[])start.Clone();
        double[] first = Solve(plan.Start, plan.PitchRad);
        approach = new QuinticTask(start, first ?? start, 0.0, approachS);
    }

    /// <summary>Planın bir turunun süresi, s (yaklaşma hariç).</summary>
    public double CycleS { get { return cycleS; } }

    /// <summary>Başlangıç noktasını ve her parçadan 24 noktayı ters kinematikle dener; sorun yoksa boş metin döner.</summary>
    public string Validate()
    {
        if (plan.Segments.Count == 0 || !(cycleS > 0.0))
            return "Görev planı boş.";
        if (Solve(plan.Start, plan.PitchRad) == null)
            return "Görevin başlangıç noktası erişim alanının veya eklem sınırlarının dışında.";
        for (int k = 0; k < plan.Segments.Count; k++)
        {
            for (int j = 1; j <= ValidationPointsPerSegment; j++)
            {
                double s = (double)j / ValidationPointsPerSegment;
                if (Solve(plan.PointOn(k, s), plan.PitchOn(k, s)) == null)
                    return "Görevin \"" + plan.Segments[k].Phase + "\" aşaması erişim alanının veya eklem sınırlarının dışına çıkıyor.";
            }
        }
        return "";
    }

    /// <summary>t anındaki referans: t &lt; Ta ise yaklaşma, sonra plan (hız ve ivme merkezî farkla).</summary>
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

    /// <summary>t anında takım noktasının olması gereken yer (referans), m.</summary>
    public Point3 PointAt(double t)
    {
        int k;
        double s;
        if (!Locate(t, out k, out s))
            return plan.Start;
        return plan.PointOn(k, s);
    }

    /// <summary>Görev aşamasının adı; yaklaşmada "başlangıç noktasına gidiyor", plan bitince "bitti".</summary>
    public string PhaseAt(double t)
    {
        int k;
        double s;
        if (!Locate(t, out k, out s))
            return "başlangıç noktasına gidiyor";
        if (!plan.Loop && t - approachS >= cycleS)
            return "bitti";
        return plan.Segments[k].Phase;
    }

    /// <summary>Tutucu açıklığı: parçanın başındaki açıklıktan sonundakine yumuşakça geçer.</summary>
    public double GripperOpeningAt(double t)
    {
        int k;
        double s;
        if (!Locate(t, out k, out s))
            return plan.InitialGripper;
        double from = k == 0 ? plan.InitialGripper : plan.Segments[k - 1].Gripper;
        return from + (plan.Segments[k].Gripper - from) * SegmentPlan.Smooth(s);
    }

    /// <summary>Blok bu parçada tutucuda mı.</summary>
    public bool CarryingAt(double t)
    {
        int k;
        double s;
        return Locate(t, out k, out s) && plan.Segments[k].Carrying;
    }

    /// <summary>Kalem bu parçada kâğıtta mı (plan bittikten sonra kalem kalkıktır).</summary>
    public bool DrawingAt(double t)
    {
        int k;
        double s;
        if (!Locate(t, out k, out s) || (!plan.Loop && t - approachS >= cycleS))
            return false;
        return plan.Segments[k].Drawing;
    }

    /// <summary>Bloğun masadaki yeri; blok yoksa null.</summary>
    public Point3 BlockPositionAt(double t)
    {
        int k;
        double s;
        if (plan.BlockStart == null)
            return null;
        return Locate(t, out k, out s) ? blockRest[k] : plan.BlockStart;
    }

    /// <summary>Bloğun yeri sözle.</summary>
    public string BlockPlaceAt(double t)
    {
        int k;
        double s;
        if (plan.BlockStart == null)
            return "";
        if (CarryingAt(t))
            return "tutucuda";
        string place = Locate(t, out k, out s) ? blockPlace[k] : plan.BlockStartPlace;
        return place.Length > 0 ? "masada, " + place + " alanında" : "masada";
    }

    // t anının hangi parçada (k) ve parçanın ne kadarında (s ∈ [0, 1]) olduğunu bulur; yaklaşmadaysa false.
    private bool Locate(double t, out int k, out double s)
    {
        k = 0;
        s = 0.0;
        double tau = t - approachS;
        if (tau < 0.0)
            return false;
        if (plan.Loop)
            tau = tau % cycleS;
        else if (tau >= cycleS)
        {
            k = plan.Segments.Count - 1;
            s = 1.0;
            return true;
        }
        k = plan.Segments.Count - 1;
        for (int j = 1; j < plan.Segments.Count; j++)
        {
            if (tau < segmentStartS[j])
            {
                k = j - 1;
                break;
            }
        }
        s = Math.Min(1.0, (tau - segmentStartS[k]) / plan.Segments[k].DurationS);
        return true;
    }

    // Yaklaşma bitmeden planın başlangıç noktası, sonra planın o anki noktası ve takım eğimi ters kinematikle çözülür.
    private double[] JointsAt(double t)
    {
        int k;
        double s;
        Locate(Math.Max(t, approachS), out k, out s);
        double[] q = Solve(plan.PointOn(k, s), plan.PitchOn(k, s));
        if (q != null)
            lastQ = q;
        return lastQ;
    }

    private double[] Solve(Point3 p, double pitchRad)
    {
        IkResult ik = InverseKinematics.Solve(parameters, p.X, p.Y, p.Z, pitchRad, plan.ElbowUp, true);
        return ik.Success ? ik.Q : null;
    }
}
