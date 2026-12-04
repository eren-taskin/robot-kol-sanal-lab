using RobotArm.Simulation.Contract;

namespace RobotArm.Simulation.Tests;

// Çekirdek gerektiren Problems() kuralları (eski SettingsValidator, ClosedLoopValidator, TaskFeasibility). Mesaj yine
// "alanAdı: açıklama" biçimindedir ve geçersiz parametreyle motor kurulmaz.
public class CoreRulesTests
{
    private static readonly RobotArmParameters Closed = new();
    private static readonly RobotArmParameters Open = new() { LoopMode = LoopMode.OpenLoop };
    private static readonly RobotArmParameters PickPlace = new() { TaskKind = TaskKind.PickPlace };

    public static TheoryData<string, string, RobotArmParameters> Invalid() => new()
    {
        // Başlangıç pozunda takım noktası masanın altında (omuz ve dirsek öne bükük).
        { "q0Rad", "zeminin altında", Closed with { Q0Rad = [0.0, 1.5, 1.4, 0.0] } },
        { "q0Rad", "zeminin altında", Open with { Q0Rad = [0.0, 1.5, 1.4, 0.0] } },
        // Kartezyen hedef erişim alanının dışında ya da masanın altında.
        { "reference.targetPosM", "uzanılamıyor", Closed with { TaskKind = TaskKind.Cartesian, Reference = new() { TargetPosM = [0.5, 0.0, 0.1] } } },
        { "reference.targetPosM", "masanın altında", Closed with { TaskKind = TaskKind.Cartesian, Reference = new() { TargetPosM = [0.2, 0.0, -0.05] } } },
        // Blok kolun dik tutucuyla erişemeyeceği yerde (eski Y24: 316 mm, en çok 186 mm).
        { "taskSettings.pickPlace.blockStartXyM", "316", PickPlace with { TaskSettings = new() { PickPlace = new() { BlockStartXyM = [0.3, 0.1] } } } },
        // Bir karede çok fazla adım: LabSession.Advance bir çağrıda en çok 20 000 adım atar.
        { "outputIntervalS", "20000", Open with { StepS = 1e-6, OutputIntervalS = 0.1 } },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void CoreRuleIsReportedWithItsFieldName(string field, string words, RobotArmParameters parameters)
    {
        List<string> problems = parameters.Problems();
        Assert.Contains(problems, p => p.StartsWith(field + ":") && p.Contains(words));
        Assert.Throws<ArgumentException>(() => new RobotArmEngine(parameters));
    }

    [Fact]
    public void LiveCartesianReferenceIsCheckedForReach() =>
        Assert.Contains(new ReferenceSettings { TargetPosM = [0.5, 0.0, 0.1] }.Problems(TaskKind.Cartesian),
            p => p.StartsWith("reference.targetPosM:"));

    // Eski ClosedLoopValidator'ın kurallarından örnekler: hepsi boş olmayan Problems() verir.
    public static TheoryData<RobotArmParameters> OldValidatorCases() => new()
    {
        Closed with { StepS = 0.0 },                                   // h ≤ 0
        Closed with { StepS = -0.001 },
        Closed with { SampleTimeS = 0.0021 },                          // Ts, h'nin tam katı değil
        Closed with { PayloadKg = 0.6 },                               // yük aralık dışı
        Closed with { EstimatedPayloadKg = 0.6 },
        Closed with { Q0Rad = [0.0, -1.6, 0.0, 0.0] },                 // eklem sınırı dışında başlangıç açısı
        Closed with { Actuator = ActuatorType.Motor },                 // motorda h ≤ 0,2 ms
        Closed with { Pid = new() { KpNmPerRad = [-1, 6, 6, 2] }, Controller = ControllerType.Pid }, // negatif kazanç
        Closed with { Sensor = new() { Type = SensorType.Encoder, EncoderCountsPerRev = 8 } },
        PickPlace with { TaskSettings = new() { PickPlace = new() { BlockMassKg = -0.1 } } },    // negatif kütle
    };

    [Theory]
    [MemberData(nameof(OldValidatorCases))]
    public void InvalidSetGivesProblems(RobotArmParameters parameters) => Assert.NotEmpty(parameters.Problems());
}
