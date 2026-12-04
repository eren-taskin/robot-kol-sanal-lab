using System.Collections.Concurrent;
using RobotArm.Api.Engine;
using RobotArm.Simulation;
using RobotArm.Simulation.Contract;

namespace RobotArm.Api.Tests;

/// <summary>Deneme motorunun davranışı; boş bırakılan alan "olmasın" demektir.</summary>
/// <param name="NaNAt">Bu numaralı karede qRad[0] NaN olur.</param>
/// <param name="ThrowAt">Bu numaralı kare istenince motor istisna atar.</param>
/// <param name="StopAfter">Bu kadar kareden sonra koşu erken durur (StopReason dolar).</param>
/// <param name="FailToBuild">Motor kurulurken istisna atar.</param>
public sealed record ProbeOptions(int? NaNAt = null, int? ThrowAt = null, int? StopAfter = null, bool FailToBuild = false)
{
    /// <summary>Erken durmanın nedeni.</summary>
    public const string StopReasonText = "eklem sınırı aşıldı (deneme)";
}

/// <summary>
/// Testlerin motoru: Simulation'daki RobotArmEngine'i sarar, istenirse bir kareyi bozar, istisna atar ya da erken
/// durur. Kaç kare çekildiğini ve koşunun bitip bitmediğini kaydeder; böylece sunucu tarafı gözlenebilir.
/// </summary>
public sealed class ProbeEngine(RobotArmParameters parameters, ProbeOptions options) : ISimulationEngine
{
    private readonly RobotArmEngine _inner = new(parameters);
    private int _pulled;

    /// <summary>Motordan çekilen kare sayısı.</summary>
    public int Pulled => Volatile.Read(ref _pulled);

    /// <summary>Koşu (iteratör) bittiğinde ya da bırakıldığında tamamlanır.</summary>
    public TaskCompletionSource Ended { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <inheritdoc />
    public string? StopReason { get; private set; }

    /// <inheritdoc />
    public IEnumerable<Frame> Run(CancellationToken cancel)
    {
        try
        {
            int index = 0;
            foreach (Frame frame in _inner.Run(cancel))
            {
                if (index == options.ThrowAt) throw new InvalidOperationException("deneme istisnası");
                if (index == options.StopAfter)
                {
                    StopReason = ProbeOptions.StopReasonText;
                    yield break;
                }
                Interlocked.Increment(ref _pulled);
                yield return index == options.NaNAt ? frame with { QRad = [double.NaN, .. frame.QRad[1..]] } : frame;
                index++;
            }
        }
        finally
        {
            Ended.TrySetResult();
        }
    }

    /// <inheritdoc />
    public void SetReference(TaskKind taskKind, ReferenceSettings reference) => _inner.SetReference(taskKind, reference);

    /// <inheritdoc />
    public void SetPayload(double payloadKg) => _inner.SetPayload(payloadKg);

    /// <inheritdoc />
    public void PressBell() => _inner.PressBell();

    /// <inheritdoc />
    public RunInfo Info => _inner.Info;
}

/// <summary>Deneme motorlarını kurar ve saklar.</summary>
public sealed class ProbeEngineFactory(ProbeOptions options) : ISimulationEngineFactory
{
    /// <summary>Kurulan motorlar, sırayla.</summary>
    public ConcurrentQueue<ProbeEngine> Created { get; } = new();

    /// <inheritdoc />
    public ISimulationEngine Create(RobotArmParameters parameters)
    {
        if (options.FailToBuild) throw new InvalidOperationException("deneme: motor kurulamadı");
        var engine = new ProbeEngine(parameters, options);
        Created.Enqueue(engine);
        return engine;
    }
}
