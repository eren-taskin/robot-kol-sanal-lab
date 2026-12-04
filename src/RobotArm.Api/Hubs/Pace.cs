namespace RobotArm.Api.Hubs;

/// <summary>
/// Canlı koşunun temposu: n. karenin duvar saatindeki vadesi (duraklamalar sayılmaz). Kılavuz 6.3: beklemeyi "her
/// karede bir aralık bekle" diye değil, "n. kare başlangıçtan n aralık sonra gider" diye hesaplarız. Windows'ta bir
/// bekleme saatin bir sonraki tıkında (~15,6 ms) biter; geç biten bekleme bir sonrakinde emilir, hata birikmez.
/// Koşu hep gerçek zamanda yürür (1×): oynatma hızı hocanın isteğiyle kaldırıldı. Tek iş parçacığı (koşu döngüsü)
/// kullanır; kilit gerekmez.
/// </summary>
public sealed class Pace
{
    /// <summary>Bir yığının duvar saatindeki süresi, ms: saniyede yaklaşık 15 mesaj (sözleşme 4.2).</summary>
    public const double BatchWallMs = 66.0;

    private readonly double _intervalMs;
    private readonly double _lastFrameS;

    /// <summary>Tempoyu kurar. Son kare koşunun süresinde (durationS) biter; vadeler onu geçmez.</summary>
    public Pace(double outputIntervalS, double durationS)
    {
        _intervalMs = outputIntervalS * 1000.0;
        _lastFrameS = durationS;
    }

    /// <summary>Bir yığındaki kare sayısı: max(1, yuvarla(66 ms / aralık)); 10 ms için 7.</summary>
    public int BatchSize => Math.Max(1, (int)Math.Round(BatchWallMs / _intervalMs, MidpointRounding.AwayFromZero));

    /// <summary>
    /// n. karenin (ilk kare 0) vadesi, etkin (duraklamasız) ms cinsinden: n · aralık. Karenin simülasyon zamanı süreyi
    /// geçemez; süre aralığın tam katı değilse son kare tam sürede gider.
    /// </summary>
    public double DueMs(long frameIndex) => Math.Min(frameIndex, _lastFrameS * 1000.0 / _intervalMs) * _intervalMs;
}
