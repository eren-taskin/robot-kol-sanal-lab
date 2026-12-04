using RobotArm.Simulation.Contract;

namespace RobotArm.Simulation.Tests;

public class ParametersTests
{
    private static readonly RobotArmParameters Closed = new();
    private static readonly RobotArmParameters Open = new() { LoopMode = LoopMode.OpenLoop };
    private static readonly RobotArmParameters PickPlace = new() { TaskKind = TaskKind.PickPlace };

    [Fact]
    public void DefaultsAreValid()
    {
        Assert.Empty(Closed.Problems());
        Assert.Empty(Open.Problems());
        Assert.Empty(PickPlace.Problems());
    }

    [Fact]
    public void DefaultRunIsTheAgreedOne()
    {
        var p = new RobotArmParameters();
        Assert.Equal(LoopMode.ClosedLoop, p.LoopMode);
        Assert.Equal(ControllerType.PayloadSignature, p.Controller);
        Assert.True(p.PayloadSignature.FuzzyEnabled);
        Assert.Equal(EnvironmentType.Earth, p.Environment);
        Assert.Equal(0.0, p.PayloadKg);
        Assert.Equal(0.0, p.EstimatedPayloadKg);
        Assert.Equal(TaskKind.JointQuintic, p.TaskKind);
        Assert.Equal(2.0, p.Reference.MotionDurationS);
        Assert.Equal(5.0, p.DurationS);
    }

    // 4 Aralık'tan beri on iki görevin hepsi web sürümünde: varsayılan ayarlarıyla her biri geçerlidir.
    [Theory]
    [InlineData(TaskKind.JointStep)]
    [InlineData(TaskKind.JointQuintic)]
    [InlineData(TaskKind.Cartesian)]
    [InlineData(TaskKind.Circle)]
    [InlineData(TaskKind.PickPlace)]
    [InlineData(TaskKind.Drawing)]
    [InlineData(TaskKind.Basketball)]
    [InlineData(TaskKind.BoxDrop)]
    [InlineData(TaskKind.Obstacle)]
    [InlineData(TaskKind.Stack)]
    [InlineData(TaskKind.JamPacking)]
    [InlineData(TaskKind.Door)]
    public void EveryTaskIsAvailableWithItsDefaults(TaskKind kind)
    {
        Assert.True(TaskSettings.IsAvailable(kind));
        Assert.Empty((Closed with { TaskKind = kind }).Problems());
    }

    [Fact]
    public void UnknownTaskIsRefused() =>
        Assert.Contains("taskKind: bilinmeyen değer", Assert.Single((Closed with { TaskKind = (TaskKind)12 }).Problems()));

    [Fact]
    public void LivePayloadCountsTheCarriedBlock()
    {
        Assert.Empty(Closed.PayloadProblems(0.45));
        Assert.Empty(PickPlace.PayloadProblems(0.4));
        Assert.NotEmpty(PickPlace.PayloadProblems(0.45)); // blok 0,1 kg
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
        { "outputIntervalS", Open with { OutputIntervalS = 0.0012 } },
        { "outputIntervalS", Open with { Solver = SolverType.DormandPrince, OutputIntervalS = 0.007 } },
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
        { "inputs", Open with { Inputs = [] } },
        { "inputs[2]", Open with { Inputs = [new(), new(), null!, new()] } },
        { "inputs[0].frequencyHz", Open with { Inputs = [new() { FrequencyHz = -1 }, new(), new(), new()] } },
        { "controller", Closed with { Controller = (ControllerType)9 } },
        { "controller", Closed with { Controller = ControllerType.Pid, Pid = null! } },
        { "pid.kiNmPerRadS", Closed with { Controller = ControllerType.Pid, Pid = new() { KiNmPerRadS = [1] } } },
        { "payloadSignature.riseTimeS", Closed with { Controller = ControllerType.PayloadSignature, PayloadSignature = new() { RiseTimeS = 0 } } },
        { "estimatedPayloadKg", Closed with { EstimatedPayloadKg = -0.1 } },
        { "sensor", Closed with { Sensor = null! } },
        { "sensor.encoderCountsPerRev", Closed with { Sensor = new() { EncoderCountsPerRev = 8 } } },
        { "reference", Closed with { Reference = null! } },
        { "reference.targetQRad[1]", Closed with { Reference = new() { TargetQRad = [0, 1.6, 0, 0] } } },
        { "reference.targetPosM", Closed with { TaskKind = TaskKind.Cartesian, Reference = new() { TargetPosM = [0.1] } } },
        { "reference.motionDurationS", Closed with { Reference = new() { MotionDurationS = 0 } } },
        { "taskKind", Closed with { TaskKind = (TaskKind)99 } },
        { "taskSettings", PickPlace with { TaskSettings = null! } },
        { "taskSettings.pickPlace", PickPlace with { TaskSettings = new() { PickPlace = null! } } },
        { "taskSettings.pickPlace.blockMassKg", PickPlace with { PayloadKg = 0.45 } },
        { "taskSettings.pickPlace.blockMassKg", PickPlace with { TaskSettings = new() { PickPlace = new() { BlockMassKg = double.NaN } } } },
        { "taskSettings.pickPlace.blockStartXyM", PickPlace with { TaskSettings = new() { PickPlace = new() { BlockStartXyM = [0.1] } } } },
        { "taskSettings.pickPlace.approachS", PickPlace with { TaskSettings = new() { PickPlace = new() { ApproachS = 0 } } } },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void InvalidValueIsReportedWithItsFieldName(string field, RobotArmParameters parameters) =>
        Assert.Contains(parameters.Problems(), p => p.StartsWith(field + ":") || p.StartsWith(field + "["));

    [Fact]
    public void LibraryReferencesOnlyTheBaseLibrary() =>
        Assert.All(typeof(RobotArmEngine).Assembly.GetReferencedAssemblies(), a => Assert.StartsWith("System.", a.Name));
}
