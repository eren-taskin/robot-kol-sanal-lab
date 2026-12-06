using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Integration;

// OMX.IT.14–15: algılayıcı ve belirlenimcilik (OMX.F.13, F.20).
[Trait("Category", "Integration")]
public class SensorIT
{
    [Fact(DisplayName = "OMX.IT.14 Sensor model")]
    public void OMX_IT_14_SensorModel()
    {
        var sensor = new JointSensor { Kind = SensorKind.Encoder, CountsPerRevolution = 4096, NoiseStdDevRad = 0.001, Seed = 1 };
        sensor.Reset();
        double r = 2.0 * Math.PI / 4096;
        double[] q = [0.5, 0.5, 0.5, 0.5], qd = new double[4], qm = new double[4], qdm = new double[4];
        var values = new List<double>();
        double offGrid = 0.0;
        for (int k = 0; k < 10_000; k++)
        {
            sensor.Measure(0.002 * k, q, qd, qm, qdm);
            values.Add(qm[0]);
            offGrid = Math.Max(offGrid, Math.Abs(qm[0] / r - Math.Round(qm[0] / r)));
        }
        double mean = values.Average();
        double std = Math.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / (values.Count - 1));
        double expectedStd = Math.Sqrt(1e-6 + r * r / 12.0);
        var ideal = new JointSensor();
        ideal.Measure(0.0, q, [0.1, 0.2, 0.3, 0.4], qm, qdm);
        bool idealExact = qm.SequenceEqual(q) && qdm.SequenceEqual([0.1, 0.2, 0.3, 0.4]);
        Write("OMX.IT.14",
            $"encoder 4096 counts/rev (step {F(r * 1000, "F4")} mrad), noise 1 mrad, seed 1, true angle 0.5 rad, 10 000 samples",
            $"largest distance from a whole multiple of the step: {E(offGrid)} steps",
            $"mean {F(mean, "F6")} rad (offset {F((mean - 0.5) * 1000, "F4")} mrad, limit +/-0.1 mrad)",
            $"standard deviation {F(std * 1000, "F4")} mrad, expected {F(expectedStd * 1000, "F4")} mrad " +
            $"(deviation {F(100 * (std / expectedStd - 1), "F2")} %, limit +/-3 %)",
            $"ideal sensor returns the true angle and speed: {idealExact}");
        Assert.True(offGrid < 1e-9);
        Assert.True(Math.Abs(mean - 0.5) <= 1e-4);
        Assert.InRange(std / expectedStd, 0.97, 1.03);
        Assert.True(idealExact);
    }

    [Fact(DisplayName = "OMX.IT.15 Determinism")]
    public void OMX_IT_15_Determinism()
    {
        List<SimulationSample> a = Run(1), b = Run(1), c = Run(2);
        int differing = 0;
        for (int n = 0; n < a.Count; n++)
            if (!(a[n].TimeS == b[n].TimeS && a[n].Q.SequenceEqual(b[n].Q) && a[n].Qd.SequenceEqual(b[n].Qd) && a[n].Tau.SequenceEqual(b[n].Tau)))
                differing++;
        int seedDiff = Enumerable.Range(0, Math.Min(a.Count, c.Count)).Count(n => !a[n].Q.SequenceEqual(c[n].Q));
        Write("OMX.IT.15",
            $"S8 (CT, encoder, 1 mrad, 10 s) seed 1 twice: {a.Count} and {b.Count} logged samples, {differing} differ in t, q, qd or tau",
            $"seed 2: {seedDiff} of {Math.Min(a.Count, c.Count)} samples have a different logged angle");
        Assert.Equal(a.Count, b.Count);
        Assert.Equal(0, differing);
        Assert.True(seedDiff >= 1);
    }

    private static List<SimulationSample> Run(int seed)
    {
        LabSession s = Omx.Session(x => Omx.S8(x, seed));
        Assert.Empty(s.Reset());
        return Omx.RunToEnd(s).History;
    }
}
