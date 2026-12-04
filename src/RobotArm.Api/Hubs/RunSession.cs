using System.Diagnostics;
using Microsoft.AspNetCore.SignalR;
using RobotArm.Api.Engine;
using RobotArm.Simulation;

namespace RobotArm.Api.Hubs;

/// <summary>
/// Bir tarayıcı sekmesinin canlı koşusu: motoru, iptali, beklemesi, hızı ve koşu döngüsü (kılavuz 6.3, sözleşme 4).
/// <para>
/// Döngü motordan kareleri duvar saatine göre çeker. Bir yığın, son karesinin vadesi gelince hesaplanır ve gönderilir:
/// sayfa hiçbir kareyi zamanından önce görmez, canlı girişler bir sonraki yığında görünür. Vade <see cref="Pace"/>
/// ile başlangıçtan hesaplanır; bekleme hatası birikmez.
/// </para>
/// </summary>
public sealed class RunSession
{
    // Uzun bir beklemede bile duraklatma ve hız değişikliği en geç bu kadar sonra fark edilir.
    private const double MaxSliceMs = 50.0;

    private readonly ISimulationEngine _engine;
    private readonly IClientProxy _client;
    private readonly ILogger _logger;

    // Durdurma, yeni koşu ya da bağlantının kopması (ConnectionAborted) koşuyu iptal eder.
    private readonly CancellationTokenSource _cancel;

    // Hub'ın iş parçacıkları (Pause, Resume, SetSpeed) ile koşu döngüsünün paylaştığı durum; hep _state kilidiyle.
    private readonly Lock _state = new();
    private readonly Stopwatch _active = Stopwatch.StartNew(); // yalnız koşu beklemiyorken işler: tempo duraklamayı saymaz
    private TaskCompletionSource? _resumed; // koşu beklerken dolu; Resume tamamlar
    private double _speed;

    // Gönderim kapısı: bir yığın yoldayken Pause onu bekler. Böylece PauseSimulation döndükten sonra hiçbir yığın gelmez.
    private readonly SemaphoreSlim _sendGate = new(1, 1);

    private Task _loop = Task.CompletedTask;

    /// <summary>Koşuyu kurar; döngü <see cref="Start"/> ile başlar.</summary>
    public RunSession(RobotArmParameters parameters, ISimulationEngine engine, IClientProxy client, ILogger logger,
        CancellationToken connectionAborted)
    {
        Parameters = parameters;
        _engine = engine;
        _client = client;
        _logger = logger;
        _speed = parameters.SpeedFactor;
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(connectionAborted);
    }

    /// <summary>Koşunun parametreleri (canlı girişlerin denetimi bunlara göre yapılır).</summary>
    public RobotArmParameters Parameters { get; }

    /// <summary>Koşunun motoru.</summary>
    public ISimulationEngine Engine => _engine;

    /// <summary>Koşu bekliyor mu.</summary>
    public bool IsPaused
    {
        get { lock (_state) return _resumed is not null; }
    }

    /// <summary>
    /// Döngüyü kendi görevinde başlatır; hub metodu beklemeden döner. Döngü bitince (süre doldu, hata, durdurma)
    /// <paramref name="onEnded"/> çağrılır.
    /// </summary>
    public void Start(Action onEnded) => _loop = Task.Run(async () =>
    {
        try
        {
            await RunLoopAsync();
        }
        finally
        {
            onEnded();
        }
    });

    /// <summary>
    /// Koşuyu bitirir ve döngünün bitmesini bekler. Döndükten sonra bu koşudan sayfaya hiçbir mesaj gitmez; yeni bir
    /// koşunun kareleri eskisininkilere karışmaz.
    /// </summary>
    public async Task StopAsync()
    {
        await _cancel.CancelAsync();
        try
        {
            await _loop;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Koşu durdurulurken hata.");
        }
    }

    /// <summary>Koşuyu bekletir; zaten bekliyorsa etkisizdir. Döndükten sonra yığın gelmez.</summary>
    public async Task PauseAsync()
    {
        await _sendGate.WaitAsync();
        try
        {
            lock (_state)
            {
                if (_resumed is not null) return;
                _active.Stop();
                _resumed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }
        finally
        {
            _sendGate.Release();
        }
    }

    /// <summary>Bekleyen koşuyu sürdürür; beklemiyorsa etkisizdir. Bekleme süresi tempoya sayılmaz.</summary>
    public void Resume()
    {
        lock (_state)
        {
            if (_resumed is null) return;
            _active.Start();
            _resumed.TrySetResult();
            _resumed = null;
        }
    }

    /// <summary>Yeni oynatma hızı (denetlenmiş). Tempo hemen, yığın boyu sonraki yığından itibaren değişir.</summary>
    public void SetSpeed(double speedFactor)
    {
        lock (_state) _speed = speedFactor;
    }

    // Gövdenin tamamı try içindedir: bu görev beklenmez, dışarı kaçan bir istisna kaybolur ve sayfa sonsuza dek kare
    // beklerdi (kılavuz Tablo 7).
    private async Task RunLoopAsync()
    {
        CancellationToken cancel = _cancel.Token;
        try
        {
            var pace = new Pace(Parameters.OutputIntervalS, Parameters.DurationS, Parameters.SpeedFactor);
            using IEnumerator<Frame> frames = _engine.Run(cancel).GetEnumerator();

            // Koşunun başında bir kez: gerçek süre, plan süresi, sabit sahne (sözleşme 4.2). İlk yığından önce gider.
            await _client.SendAsync("RunStarted", _engine.Info, cancel);
            var batch = new List<Frame>();
            long next = 0; // sıradaki karenin numarası; ilk kare 0 (t = 0)
            bool more = true;
            bool warned = false;
            while (more)
            {
                int size = pace.BatchSize;
                await WaitUntilDueAsync(pace, next + size - 1, cancel);

                batch.Clear();
                while (batch.Count < size && (more = frames.MoveNext())) batch.Add(frames.Current);
                if (batch.Count == 0) break;
                if (!warned) warned = WarnIfNotFinite(batch);

                await SendBatchAsync(batch.ToArray(), cancel);
                next += batch.Count;
            }

            cancel.ThrowIfCancellationRequested(); // durdurulan koşu SimulationComplete göndermez
            if (_engine.StopReason is { } reason) await _client.SendAsync("SimulationError", reason, cancel);
            else await _client.SendAsync("SimulationComplete", cancel);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            // Kullanıcı durdurdu, yeni koşu başladı ya da sekme kapandı: sayfaya hiçbir şey gönderilmez.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Koşu motorda hata verdi.");
            if (cancel.IsCancellationRequested) return;
            try
            {
                await _client.SendAsync("SimulationError", $"Koşu motorda hata verdi: {ex.Message}", CancellationToken.None);
            }
            catch (Exception sendError)
            {
                _logger.LogWarning(sendError, "Hata mesajı sayfaya gönderilemedi.");
            }
        }
    }

    // Duraklamayı ve hız değişikliğini gözeterek kare frameIndex'in vadesine kadar bekler.
    private async Task WaitUntilDueAsync(Pace pace, long frameIndex, CancellationToken cancel)
    {
        while (true)
        {
            Task? resumed;
            double activeMs, speed;
            lock (_state)
            {
                resumed = _resumed?.Task;
                activeMs = _active.Elapsed.TotalMilliseconds;
                speed = _speed;
            }
            if (resumed is not null)
            {
                await resumed.WaitAsync(cancel);
                continue;
            }

            pace.ChangeSpeed(speed, activeMs);
            double waitMs = pace.DueMs(frameIndex) - activeMs;
            if (waitMs < 1.0) return;
            await Task.Delay(TimeSpan.FromMilliseconds(Math.Min(waitMs, MaxSliceMs)), cancel);
        }
    }

    // Yığını gönderir; koşu beklerken göndermez. Kapı, Pause ile gönderimin aynı anda olmasını önler.
    private async Task SendBatchAsync(Frame[] frames, CancellationToken cancel)
    {
        while (true)
        {
            Task? resumed;
            lock (_state) resumed = _resumed?.Task;
            if (resumed is not null) await resumed.WaitAsync(cancel);

            await _sendGate.WaitAsync(cancel);
            try
            {
                if (IsPaused) continue; // Pause, kapıyı beklerken geldi: sürdürülene kadar bekle
                await _client.SendAsync("FrameBatch", frames, cancel);
                return;
            }
            finally
            {
                _sendGate.Release();
            }
        }
    }

    // Sözleşme NaN göndermez; motor sayısal patlamayı StopReason ile bildirmelidir. Yine de gelirse "NaN" emniyet ağı
    // bağlantıyı korur; burada koşu başına bir kez günlüğe uyarı yazılır.
    private bool WarnIfNotFinite(List<Frame> batch)
    {
        foreach (Frame frame in batch)
        {
            if (FrameChecks.FirstNonFinite(frame) is not { } field) continue;
            _logger.LogWarning(
                "Karede sonlu olmayan sayı: {Field}, t = {TimeS} s. JSON'a \"NaN\" olarak yazılıyor; motor bunu StopReason ile bildirmeli.",
                field, frame.TS);
            return true;
        }
        return false;
    }
}
