using RobotArm.Simulation;

namespace RobotArm.Simulation.Tests;

public class ParametersTests
{
    private static readonly RobotArmParameters Closed = new() { LoopMode = LoopMode.ClosedLoop };

    [Fact]
    public void DefaultsAreValid()
    {
        Assert.Empty(new RobotArmParameters().Problems());
        Assert.Empty(Closed.Problems());
    }

    [Theory]
    [InlineData(ControllerType.Pid)]
    [InlineData(ControllerType.ComputedTorque)]
    [InlineData(ControllerType.SuperTwisting)]
    [InlineData(ControllerType.FeedForwardSuperTwisting)]
    [InlineData(ControllerType.PdGravity)]
    [InlineData(ControllerType.PayloadSignature)]
    public void EveryControllersDefaultGainsAreValid(ControllerType controller) =>
        Assert.Empty((Closed with { Controller = controller }).Problems());

    public static TheoryData<string, RobotArmParameters> Invalid() => new()
    {
        { "loopMode", Closed with { LoopMode = (LoopMode)9 } },
        { "solver", Closed with { Solver = (SolverType)9 } },
        { "stepS", Closed with { StepS = 0 } },
        { "stepS", Closed with { StepS = double.NaN } },
        { "stepS", Closed with { Actuator = ActuatorType.Motor } },
        { "relativeTolerance", Closed with { Solver = SolverType.DormandPrince, RelativeTolerance = 0 } },
        { "absoluteTolerance", Closed with { Solver = SolverType.DormandPrince, AbsoluteTolerance = -1 } },
        { "sampleTimeS", Closed with { SampleTimeS = 0.06 } },
        { "sampleTimeS", Closed with { SampleTimeS = 0.0012 } },
        { "outputIntervalS", Closed with { OutputIntervalS = 0.003 } },
        { "outputIntervalS", new RobotArmParameters { OutputIntervalS = 0.0012 } },
        { "outputIntervalS", new RobotArmParameters { Solver = SolverType.DormandPrince, OutputIntervalS = 0.007 } },
        { "outputIntervalS", Closed with { DurationS = 600, OutputIntervalS = 0.002 } },
        { "durationS", Closed with { DurationS = 601 } },
        { "durationS", Closed with { DurationS = 0.004 } },
        { "speedFactor", Closed with { SpeedFactor = 0 } },
        { "environment", Closed with { Environment = (EnvironmentType)9 } },
        { "customGravityMps2", Closed with { Environment = EnvironmentType.Custom, CustomGravityMps2 = 101 } },
        { "payloadKg", Closed with { PayloadKg = 0.51 } },
        { "q0Rad", Closed with { Q0Rad = [0, 0, 0] } },
        { "q0Rad", Closed with { Q0Rad = null! } },
        { "q0Rad[3]", Closed with { Q0Rad = [0, 0, 0, 2.0] } },
        { "qDot0RadPerS[1]", Closed with { QDot0RadPerS = [0, double.PositiveInfinity, 0, 0] } },
        { "inputs", new RobotArmParameters { Inputs = [] } },
        { "inputs[2]", new RobotArmParameters { Inputs = [new(), new(), null!, new()] } },
        { "inputs[0].frequencyHz", new RobotArmParameters { Inputs = [new() { FrequencyHz = -1 }, new(), new(), new()] } },
        { "controller", Closed with { Controller = (ControllerType)9 } },
        { "controller", Closed with { Controller = ControllerType.Pid, Pid = null! } },
        { "pid.kiNmPerRadS", Closed with { Controller = ControllerType.Pid, Pid = new() { KiNmPerRadS = [1] } } },
        { "payloadSignature.riseTimeS", Closed with { Controller = ControllerType.PayloadSignature, PayloadSignature = new() { RiseTimeS = 0 } } },
        { "estimatedPayloadKg", Closed with { EstimatedPayloadKg = -0.1 } },
        { "sensor", Closed with { Sensor = null! } },
        { "sensor.encoderCountsPerRev", Closed with { Sensor = new() { EncoderCountsPerRev = 8 } } },
        { "reference", Closed with { Reference = null! } },
        { "reference.targetQRad[1]", Closed with { Reference = new() { TargetQRad = [0, 1.6, 0, 0] } } },
        { "reference.targetPosM", Closed with { Reference = new() { Type = ReferenceType.Cartesian, TargetPosM = [0.1] } } },
        { "reference.motionDurationS", Closed with { Reference = new() { MotionDurationS = 0 } } },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void InvalidValueIsReportedWithItsFieldName(string field, RobotArmParameters parameters) =>
        Assert.Contains(parameters.Problems(), p => p.StartsWith(field + ":") || p.StartsWith(field + "["));

    [Fact]
    public void LibraryReferencesOnlyTheBaseLibrary() =>
        Assert.All(typeof(RobotArmEngine).Assembly.GetReferencedAssemblies(), a => Assert.StartsWith("System.", a.Name));
}
