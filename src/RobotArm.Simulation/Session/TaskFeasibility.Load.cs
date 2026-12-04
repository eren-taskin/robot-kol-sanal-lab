using System;
using RobotArm.Simulation.Dynamics;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Yapılabilirlik denetiminin ikinci kısmı: taşınan yük motorların gücünü aşıyor mu ve Kartezyen hedefe uzanılabiliyor mu.
/// Yük denetimi görevin referansı boyunca, kol bir şey tutarken, her eklemin yalnız yerçekimine karşı istediği torku
/// motorun tork sınırıyla karşılaştırır (hızlanma için daha fazlası gerekir; bu bir alt sınırdır).
/// </summary>
public static partial class TaskFeasibility
{
    private const double LoadSampleS = 0.05;

    /// <summary>
    /// Yük denetimi: kol bir şey tutarken yerçekimine karşı gereken tork bir eklemde motor sınırını aşıyorsa neden,
    /// yoksa boş metin. payloadKg: uçtaki sabit yük; görevin taşıdığı blok ya da top buna eklenir.
    /// </summary>
    public static string LoadProblem(ClosedLoopSettings c, ArmParameters p, double gravityMps2, double payloadKg)
    {
        double carried = c.Task == TaskKind.Basketball ? c.BallMassKg : c.BlockMassKg;
        string error;
        IReferenceTask task = ClosedLoopBuilder.CreateTask(c, p, new double[4], out error, gravityMps2);
        ITaskStatus status = task as ITaskStatus;
        double endS = ClosedLoopBuilder.PlanDurationS(c);
        if (task == null || status == null || double.IsNaN(endS) || carried <= 0.0)
            return "";
        int joint;
        double need = PeakHoldingTorque(task, status, p, gravityMps2, payloadKg + carried, endS, out joint);
        if (need <= p.TorqueLimitNm)
            return "";
        double lo = 0.0, hi = carried;
        for (int k = 0; k < 30; k++)
        {
            double mid = 0.5 * (lo + hi);
            if (PeakHoldingTorque(task, status, p, gravityMps2, payloadKg + mid, endS, out _) <= p.TorqueLimitNm)
                lo = mid;
            else
                hi = mid;
        }
        return "Yük çok ağır: " + Grams(carried) + " g ile " + (joint + 1) + ". eklem yalnız yerçekimine karşı "
            + need.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " N·m ister, motor en çok "
            + p.TorqueLimitNm.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " N·m verir. Kol bu görevde en çok ≈ "
            + Grams(lo) + " g taşıyabilir.";
    }

    /// <summary>Kartezyen hedef: masanın altındaysa ya da kol oraya uzanamıyorsa sayılarla neden, yoksa boş metin.</summary>
    public static string CartesianProblem(ClosedLoopSettings c, ArmParameters p)
    {
        Point3 t = c.CartesianTarget;
        if (t.Z < 0.0)
            return "Kartezyen hedef masanın altında (z = " + Mm(t.Z) + " mm): takım noktası masanın içine giremez.";
        if (InverseKinematics.Solve(p, t.X, t.Y, t.Z, c.PitchRad, c.ElbowUp, true).Success)
            return "";
        double r = Reach.RadiusOf(t), rMin, rMax, deg = c.PitchRad * 180.0 / Math.PI;
        string tilt = "ψ = " + deg.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "° eğimle";
        if (!Reach.RadialRange(p, t.Z, t.Z, c.PitchRad, c.ElbowUp, out rMin, out rMax))
            return "Kartezyen hedef: kol " + Mm(t.Z) + " mm yükseklikte " + tilt + " hiçbir yere uzanamaz: yüksekliği ya da takım eğimini değiştirin.";
        return "Kartezyen hedefe uzanılamıyor: hedef tabandan " + Mm(r) + " mm uzakta; " + Mm(t.Z) + " mm yükseklikte " + tilt + " kol "
            + Mm(rMin) + "–" + Mm(rMax) + " mm arasına uzanır.";
    }

    // Görev boyunca kol bir şey tutarken (ya da kalem kâğıttayken değil, yalnız taşırken) en büyük yerçekimi torku, N·m.
    private static double PeakHoldingTorque(IReferenceTask task, ITaskStatus status, ArmParameters p, double g, double massKg,
        double endS, out int joint)
    {
        ArmDynamics d = new ArmDynamics(new Payload(Math.Min(massKg, Payload.MaxMassKg)).ApplyTo(p), g);
        double peak = 0.0;
        joint = 0;
        for (double t = 0.0; t <= endS; t += LoadSampleS)
        {
            if (!status.CarryingAt(t))
                continue;
            double[] tau = d.GravityVector(task.At(t).Q);
            for (int i = 0; i < 4; i++)
            {
                if (Math.Abs(tau[i]) > peak)
                {
                    peak = Math.Abs(tau[i]);
                    joint = i;
                }
            }
        }
        return peak;
    }

    private static string Grams(double kg)
    {
        return Math.Round(kg * 1000.0).ToString("0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
