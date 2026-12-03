using System.Diagnostics;
using Microsoft.AspNetCore.SignalR;
using RobotArm.Simulation;

namespace RobotArm.Api.Hubs;

/// <summary>
/// Bir tarayıcı sekmesinin canlı koşusu: motoru, iptali, beklemesi, hızı ve koşu döngüsü. En basit hali; Alper
/// geliştirecek ve kılavuz Tablo 5 ölçümlerini yapacak.
/// </summary>
public sealed class RunSession(RobotArmParameters parameters)
{
    private const double BatchMs = 66.0;

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Stopwatch _pauseClock = new(); // yalnız beklerken çalışır
    private volatile bool _paused;
    private double _speed = parameters.SpeedFactor; // Volatile.Read/Write ile erişilir

    /// <summary>Koşunun parametreleri.</summary>
    public RobotArmParameters Parameters { get; } = parameters;

    /// <summary>Motor.</summary>
    public RobotArmEngine Engine { get; } = new(parameters);

    /// <summary>İptal.</summary>
    public CancellationTokenSource Cancel { get; } = new();

    /// <summary>Koşuyu bekletir.</summary>
    public void Pause()
    {
        if (_paused) return;
        _paused = true;
        _pauseClock.Start();
    }

    /// <summary>Koşuyu sürdürür.</summary>
    public void Resume()
    {
        if (!_paused) return;
        _pauseClock.Stop();
        _paused = false;
    }

    /// <summary>Yeni hız; bir sonraki yığından itibaren geçerlidir.</summary>
    public void SetSpeed(double speedFactor) => Volatile.Write(ref _speed, speedFactor);

    /// <summary>
    /// Motordan kare çeker ve duvar saatiyle eş tutar. Kareler yaklaşık 66 ms'lik (duvar saati) yığınlarla gider.
    /// Gövdenin tamamı try içindedir: bu görev beklenmez, dışarı kaçan bir istisna sessizce kaybolurdu.
    /// </summary>
    public async Task RunLoop(IClientProxy client)
    {
        CancellationToken cancel = Cancel.Token;
        try
        {
            double intervalMs = Parameters.OutputIntervalS * 1000.0;
            var batch = new List<Frame>();
            double speed = Volatile.Read(ref _speed);
            int batchSize = BatchSize(intervalMs, speed);

            // Tempo: yığının son karesi, önceki yığınların sürelerinin toplamında gönderilmiş olmalıdır. Süre her
            // yığında o andaki hızla eklenir; böylece hız değişince geçmişin vadesi kaymaz.
            double dueMs = 0.0;
            foreach (Frame frame in Engine.Run(cancel))
            {
                batch.Add(frame);
                if (batch.Count < batchSize) continue;

                dueMs += batch.Count * intervalMs / speed;
                await client.SendAsync("FrameBatch", batch.ToArray(), cancel);
                batch.Clear();

                double activeMs = _clock.Elapsed.TotalMilliseconds - _pauseClock.Elapsed.TotalMilliseconds;
                if (dueMs - activeMs > 1.0) await Task.Delay((int)(dueMs - activeMs), cancel);
                while (_paused) await Task.Delay(50, cancel);

                speed = Volatile.Read(ref _speed);
                batchSize = BatchSize(intervalMs, speed);
            }

            if (cancel.IsCancellationRequested) return;
            if (batch.Count > 0) await client.SendAsync("FrameBatch", batch.ToArray(), cancel);
            if (Engine.StopReason is { } reason) await client.SendAsync("SimulationError", reason, cancel);
            else await client.SendAsync("SimulationComplete", cancel);
        }
        catch (OperationCanceledException)
        {
            // Kullanıcı durdurdu ya da sekme kapandı.
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Koşu başarısız: {ex}");
            await client.SendAsync("SimulationError", ex.Message);
        }
    }

    private static int BatchSize(double intervalMs, double speed) =>
        Math.Max(1, (int)Math.Round(BatchMs * speed / intervalMs));
}
