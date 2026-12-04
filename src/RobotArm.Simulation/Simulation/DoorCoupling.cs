using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Kol ile kapıyı birbirine bağlar. Her çözücü adımının başında görev olayları (zil, kavrama, kapama, bırakma)
/// işlenir, tutucunun kapıya uyguladığı kuvvet F hesaplanır ve kola tepkisi τ = J_pᵀ(−F) dış tork olarak yazılır.
/// Adımın sonunda kapı aynı F ile, müşteriler kapının yeni açısıyla ilerler. Kuvvet adım boyunca sabittir
/// (kademeli açık eşleme); h = 0,5 ms'de kavrama yayının hω ≈ 0,1'dir, eşleme kararlıdır.
/// </summary>
public static class DoorCoupling
{
    /// <summary>Kapı görevini tesise bağlar (ClosedLoopBuilder çağırır).</summary>
    public static void Attach(OpenLoopSimulator plant, DoorTask task)
    {
        plant.BeforeSolverStep = sim => BeforeStep(sim, task);
        plant.AfterSolverStep = sim => AfterStep(sim, task);
    }

    private static void BeforeStep(OpenLoopSimulator sim, DoorTask task)
    {
        Point3 p = ForwardKinematics.ToolPosition(sim.Parameters, sim.State.Q);
        Point3 v = ToolJacobian.Velocity(sim.Parameters, sim.State.Q, sim.State.Qd);
        task.Update(sim.TimeS, p);
        Point3 f = task.Door.ForceFromGripper(p, v);
        double[] tau = ToolJacobian.TorqueFromForce(sim.Parameters, sim.State.Q, -f.X, -f.Y, 0.0);
        for (int i = 0; i < 4; i++)
            sim.ExternalTorque[i] = tau[i];
    }

    private static void AfterStep(OpenLoopSimulator sim, DoorTask task)
    {
        task.Door.Advance(sim.StepSizeS);
        task.Customers.Advance(sim.TimeS, sim.StepSizeS, task.Door.AngleRad);
    }
}
