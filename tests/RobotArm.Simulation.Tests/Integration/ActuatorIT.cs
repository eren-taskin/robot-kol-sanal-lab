using RobotArm.Simulation.Controllers;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Motor;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Solvers;
using RobotArm.Simulation.Tasks;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Integration;

// OMX.IT.7–9: motor modeli, tork sınırı, örnekleme ve tutma (OMX.F.5, F.6, F.10).
[Trait("Category", "Integration")]
public class ActuatorIT
{
    // Test dublörü kontrolcü: istenen torku verir, her çağrının zamanını sayar.
    private sealed class DoubleController(Func<int, double, double> command) : IController
    {
        public List<double> Calls { get; } = [];

        public void Reset() => Calls.Clear();

        public double[] Compute(double t, double[] q, double[] qd, double[] qRef, double[] qdRef, double[] qddRef)
        {
            double u = command(Calls.Count, t);
            Calls.Add(t);
            return [u, u, u, u];
        }
    }

    // Yörüngede (g = 0), q0 = 0'da duran kol; h = 0,5 ms, Ts = 2 ms, ideal tork eyleyicisi, ideal algılayıcı.
    private static ClosedLoopSimulator Loop(IController controller)
    {
        var plant = new OpenLoopSimulator(ArmParameters.Default(), GravityEnvironment.Orbit(), new Payload(0.0), new Rk4Solver());
        plant.StepSizeS = 0.0005;
        var loop = new ClosedLoopSimulator(plant, controller, new JointStepTask(new double[4], new double[4], 0.0), new JointSensor(),
            ActuatorKind.IdealTorque, 0.002);
        loop.Reset(ArmState.AtRest(0.0, 0.0, 0.0, 0.0));
        return loop;
    }

    [Fact(DisplayName = "OMX.IT.7 Motor model")]
    public void OMX_IT_7_MotorModel()
    {
        DcMotor m = DcMotor.Xm430W350(ArmParameters.Default().GearRatio);
        double stall = m.Torque(12.0, 0.0, 100.0);
        double noLoad = 12.0 / (m.GearRatio * m.BackEmfConstantVsPerRad);
        double atNoLoad = m.Torque(12.0, noLoad, 100.0);
        double inverse = 0.0;
        foreach (double v in new[] { -12.0, -7.5, -1.0, 0.0, 2.5, 6.0, 11.9 })
            foreach (double w in new[] { -4.0, -1.0, 0.0, 0.7, 3.0 })
                inverse = Math.Max(inverse, Math.Abs(m.VoltageFor(m.Torque(v, w, 100.0), w) - v));
        double at20 = m.Torque(20.0, 3.0, 4.1), at12 = m.Torque(12.0, 3.0, 4.1);
        Write("OMX.IT.7",
            $"12 V, qd = 0: tau = {F(stall, "F6")} N m (data sheet 4.100)",
            $"no-load speed 12/(N Ke) = {F(noLoad, "F4")} rad/s = {F(noLoad * 60 / (2 * Math.PI), "F2")} rpm; tau there = {E(atNoLoad)} N m (limit 1e-9)",
            $"inverse model V -> tau -> V over 35 points: largest voltage error {E(inverse)} V (limit 1e-12)",
            $"request 20 V at qd = 3 rad/s: tau = {F(at20, "F6")} N m; 12 V gives {F(at12, "F6")} N m");
        Assert.Equal(4.100, stall, 3);
        Assert.Equal(4.8171, noLoad, 4);
        Assert.True(Math.Abs(atNoLoad) <= 1e-9);
        Assert.True(inverse <= 1e-12);
        Assert.Equal(at12, at20);
    }

    [Fact(DisplayName = "OMX.IT.8 Torque limit")]
    public void OMX_IT_8_TorqueLimit()
    {
        var controller = new DoubleController((_, t) => t < 0.01 - 1e-9 ? 10.0 : -10.0);
        ClosedLoopSimulator loop = Loop(controller);
        var log = new List<SimulationSample>();
        for (int k = 0; k < 10; k++) log.AddRange(loop.Step());
        var first = log.Where(x => x.TimeS <= 0.01 + 1e-9).ToList();
        var second = log.Where(x => x.TimeS > 0.01 + 1e-9).ToList();
        Write("OMX.IT.8",
            $"test-double controller: +10 N m for 0-10 ms, then -10 N m; {log.Count} plant samples logged",
            $"applied tau while +10 requested: {Range(first)} N m; while -10 requested: {Range(second)} N m",
            $"logged command (taucmd) {F(first[0].TauCommand[0])} / {F(second[0].TauCommand[0])} N m");
        Assert.All(first, x => Assert.All(x.Tau, v => Assert.Equal(4.1, v)));
        Assert.All(second, x => Assert.All(x.Tau, v => Assert.Equal(-4.1, v)));
    }

    [Fact(DisplayName = "OMX.IT.9 Sampling and hold")]
    public void OMX_IT_9_SamplingAndHold()
    {
        var controller = new DoubleController((n, _) => 0.001 * (n % 7)); // her örnekte farklı küçük tork
        ClosedLoopSimulator loop = Loop(controller);
        int heldWrong = 0, samples = 0;
        while (loop.Plant.TimeS < 1.0 - 1e-9)
        {
            List<SimulationSample> fresh = loop.Step();
            double u = 0.001 * ((controller.Calls.Count - 1) % 7);
            samples += fresh.Count;
            heldWrong += fresh.Count(x => x.Tau.Any(v => v != u));
        }
        double timeError = controller.Calls.Select((t, k) => Math.Abs(t - 0.002 * k)).Max();
        LabSession s = Omx.Session(x => { x.ClosedLoop = true; x.Closed.SamplePeriodS = 0.0022; });
        List<string> errors = s.Reset();
        Write("OMX.IT.9",
            $"h = 0.5 ms, Ts = 2 ms, 1 s: controller called {controller.Calls.Count} times, first at {F(controller.Calls[0] * 1000)} ms, " +
            $"last at {F(controller.Calls[^1] * 1000, "F3")} ms, largest deviation from k*Ts {E(timeError)} s",
            $"{samples} plant samples, {heldWrong} with a torque different from the held command",
            $"Ts = 2.2 ms: {errors.Count} message(s): \"{string.Join(" ", errors)}\"");
        Assert.Equal(500, controller.Calls.Count);
        Assert.True(timeError < 1e-9);
        Assert.Equal(0, heldWrong);
        Assert.Contains(errors, e => e.Contains("Ts") && e.Contains("h"));
    }

    private static string Range(List<SimulationSample> s) =>
        $"{F(s.Min(x => x.Tau.Min()))} to {F(s.Max(x => x.Tau.Max()))}";
}
