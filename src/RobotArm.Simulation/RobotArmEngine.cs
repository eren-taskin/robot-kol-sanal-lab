#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace RobotArm.Simulation;

/// <summary>
/// DİKKAT, GEÇİCİ: motor şu an SAHTE MODDA çalışır (RobotArmEngine.Fake.cs). Kareler gerçek modelden değil, sinüslerden
/// gelir; yalnız Api ve Web geliştirmesi içindir, hiçbir sayısı sonuç olarak kullanılamaz. Eren gerçek çekirdeği
/// bağlayınca Fake dosyası silinecek ve bu not kalkacak.
/// <para>
/// Bir koşu. Run, istendikçe bir kare verir; saati, iş parçacığını, sayfayı ve ağı bilmez. Bir motor bir kez koşulur.
/// Dosyanın üst yarısı (kuyruk ve Run) kalıcıdır; "Eren dolduracak" başlığının altı gerçek modelle değişecek.
/// </para>
/// </summary>
public sealed partial class RobotArmEngine
{
    private readonly RobotArmParameters _parameters;

    // Başka iş parçacıklarından gelen canlı girişler burada bekler; Run onları iki kare arasında, kendi iş parçacığında
    // uygular. Modele yalnız tek bir iş parçacığı dokunur.
    private readonly ConcurrentQueue<Action> _commands = new();

    /// <summary>Denetlenmiş parametrelerle motoru kurar. Geçersiz parametrede ArgumentException atar.</summary>
    public RobotArmEngine(RobotArmParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        List<string> problems = parameters.Problems();
        if (problems.Count > 0) throw new ArgumentException(string.Join(" ", problems), nameof(parameters));
        _parameters = parameters;
        BuildRun();
    }

    /// <summary>Koşu süre dolmadan durduysa nedeni (eklem sınırı, zemin, sayısal patlama); yoksa null.</summary>
    public string? StopReason { get; private set; }

    /// <summary>Canlı giriş: yeni referans. Çağıran önce reference.Problems() ile denetler; sonraki kareden önce uygulanır.</summary>
    public void SetReference(ReferenceSettings reference) => _commands.Enqueue(() => ApplyReference(reference));

    /// <summary>Canlı giriş: gerçek yük, kg. Çağıran önce PayloadProblems ile denetler; sonraki kareden önce uygulanır.</summary>
    public void SetPayload(double payloadKg) => _commands.Enqueue(() => ApplyPayload(payloadKg));

    /// <summary>Bütün koşu, kare kare. Kare istenmeden hiçbir şey hesaplanmaz; ilk kare t = 0 anıdır.</summary>
    public IEnumerable<Frame> Run(CancellationToken cancel = default)
    {
        yield return Snapshot();
        while (!Finished && !cancel.IsCancellationRequested)
        {
            while (_commands.TryDequeue(out Action? command)) command();
            AdvanceOneFrame();
            yield return Snapshot();
        }
    }

    // ---- Eren dolduracak: gerçek modelle değişecek kısım. Şimdilik hepsi sahte moda gider. ----

    // Koşuyu kurar: model, çözücü, kontrolcü, başlangıç durumu.
    private void BuildRun() => FakeBuild();

    // Süre doldu mu ya da koşu durdu mu.
    private bool Finished => FakeFinished;

    // Bir kare aralığı (outputIntervalS) ilerletir; model durursa StopReason özelliğini yazar.
    private void AdvanceOneFrame() => FakeAdvance();

    // Yeni referans: hareket o andaki referanstan hemen başlar (startTimeS kullanılmaz).
    private void ApplyReference(ReferenceSettings reference) => FakeApplyReference(reference);

    // Yeni gerçek yük; kontrolcünün tahmini yükü değişmez.
    private void ApplyPayload(double payloadKg) => FakeApplyPayload(payloadKg);

    // Sayfanın gösterdiği değerleri o anki durumdan okur.
    private Frame Snapshot() => FakeSnapshot();
}
