using RobotArm.Simulation;
using RobotArm.Simulation.Contract;

namespace RobotArm.Api.Engine;

/// <summary>
/// Hub'ın ve HTTP uçlarının gördüğü motor: bir koşu, istendikçe bir kare. Sunucu motoru yalnız bu arayüzle tanır;
/// hangi motorun kullanılacağı tek yerde, Program.cs'teki <see cref="ISimulationEngineFactory"/> kaydında seçilir.
/// </summary>
public interface ISimulationEngine
{
    /// <summary>Koşu süre dolmadan durduysa nedeni (eklem sınırı, zemin, sayısal patlama); yoksa null.</summary>
    string? StopReason { get; }

    /// <summary>Bütün koşu, kare kare (iteratör). Saat bilmez: kareyi çağıran istedikçe hesaplar.</summary>
    IEnumerable<Frame> Run(CancellationToken cancel);

    /// <summary>Canlı referans; denetlenmiş olarak gelir, sonraki kareden önce uygulanır.</summary>
    void SetReference(TaskKind taskKind, ReferenceSettings reference);

    /// <summary>Canlı gerçek yük, kg; denetlenmiş olarak gelir, sonraki kareden önce uygulanır.</summary>
    void SetPayload(double payloadKg);

    /// <summary>Canlı giriş: kapının ziline basılır; görevi çağıran (hub) denetler, sonraki kareden önce uygulanır.</summary>
    void PressBell();

    /// <summary>Koşunun başında bilinenler (süre, plan süresi, sabit sahne, kolun ölçüleri); kurulunca hazırdır.</summary>
    RunInfo Info { get; }
}

/// <summary>Her koşu için yeni bir motor kurar. DI'da tekil (singleton) olarak kayıtlıdır.</summary>
public interface ISimulationEngineFactory
{
    /// <summary>Denetlenmiş parametrelerle bir motor kurar; motor kurulamazsa istisna atar.</summary>
    ISimulationEngine Create(RobotArmParameters parameters);
}

/// <summary>
/// Simulation kütüphanesindeki <see cref="RobotArmEngine"/>. Şu an sahte modda çalışır; Eren gerçek çekirdeği
/// bağladığında bu sınıf değişmez, çünkü RobotArmEngine'in yalnız içi değişir.
/// </summary>
public sealed class RobotArmEngineFactory : ISimulationEngineFactory
{
    /// <inheritdoc />
    public ISimulationEngine Create(RobotArmParameters parameters) => new Adapter(new RobotArmEngine(parameters));

    private sealed class Adapter(RobotArmEngine engine) : ISimulationEngine
    {
        public string? StopReason => engine.StopReason;

        public IEnumerable<Frame> Run(CancellationToken cancel) => engine.Run(cancel);

        public void SetReference(TaskKind taskKind, ReferenceSettings reference) => engine.SetReference(taskKind, reference);

        public void SetPayload(double payloadKg) => engine.SetPayload(payloadKg);

        public void PressBell() => engine.PressBell();

        public RunInfo Info => engine.Info;
    }
}
