using RobotArm.Api.Hubs;
using RobotArm.Simulation;

namespace RobotArm.Api.Tests;

/// <summary>Tempo hesabı (Pace) ve NaN denetimi (FrameChecks): saatsiz, kesin sayılarla.</summary>
public class PaceTests
{
    [Theory]
    [InlineData(0.01, 7)] // sözleşme 4.2: 10 ms için 7 kare (hep 1×)
    [InlineData(0.005, 13)]
    [InlineData(0.02, 3)]
    [InlineData(0.1, 1)] // en az 1
    public void BatchSizeFollowsTheContract(double intervalS, int expected) =>
        Assert.Equal(expected, new Pace(intervalS, 30.0).BatchSize);

    [Fact]
    public void FrameNIsDueNIntervalsAfterTheStart()
    {
        var pace = new Pace(0.01, 30.0);
        Assert.Equal(0.0, pace.DueMs(0), 9);
        Assert.Equal(60.0, pace.DueMs(6), 9);
        Assert.Equal(30_000.0, pace.DueMs(3000), 9);
        Assert.Equal(30_000.0, pace.DueMs(3005), 9); // son yığın süreyi geçmez
    }

    [Fact]
    public void LastFrameOfARunThatIsNotAWholeNumberOfIntervalsIsDueAtTheEnd() =>
        Assert.Equal(25.0, new Pace(0.01, 0.025).DueMs(3), 9);

    [Fact]
    public void FrameChecksNameTheFirstNonFiniteField()
    {
        Frame frame = new RobotArmEngine(new RobotArmParameters()).Run().First();
        Assert.Null(FrameChecks.FirstNonFinite(frame));
        Assert.Equal("qRad", FrameChecks.FirstNonFinite(frame with { QRad = [double.NaN, 0, 0, 0] }));
        Assert.Equal("gainScale", FrameChecks.FirstNonFinite(frame with { GainScale = double.PositiveInfinity }));
        Assert.Equal("jointPosM", FrameChecks.FirstNonFinite(frame with { JointPosM = [[0, 0, double.NaN]] }));
    }
}
