namespace RobotArm.Api.Hubs;

/// <summary>
/// Canlı koşunun temposu: n. karenin duvar saatindeki vadesi (duraklamalar sayılmaz). Kılavuz 6.3: beklemeyi "her
/// karede bir aralık bekle" diye değil, "n. kare başlangıçtan n aralık sonra gider" diye hesaplarız. Windows'ta bir
/// bekleme saatin bir sonraki tıkında (~15,6 ms) biter; geç biten bekleme bir sonrakinde emilir, hata birikmez.
/// <para>
/// Oynatma hızı (speedFactor) vadeyi ölçekler: vade(n) = çapaMs + (n − çapaKare) · aralık / hız. Hız değişince çapa o
/// anki oynatma konumuna taşınır; geçmişin vadesi kaymaz, kalanı yeni hızla sürer. Tek iş parçacığı (koşu döngüsü)
/// kullanır; kilit gerekmez.
/// </para>
/// </summary>
public sealed class Pace
{
    /// <summary>Bir yığının duvar saatindeki süresi, ms: saniyede yaklaşık 15 mesaj (sözleşme 4.2).</summary>
    public const double BatchWallMs = 66.0;

    private readonly double _intervalMs;
    private readonly double _lastFrameS;
    private double _anchorFrame;
    private double _anchorMs;

    /// <summary>Tempoyu kurar. Son kare koşunun süresinde (durationS) biter; vadeler onu geçmez.</summary>
    public Pace(double outputIntervalS, double durationS, double speedFactor)
    {
        _intervalMs = outputIntervalS * 1000.0;
        _lastFrameS = durationS;
        Speed = speedFactor;
    }

    /// <summary>Şu anki oynatma hızı.</summary>
    public double Speed { get; private set; }

    /// <summary>Bir yığındaki kare sayısı: max(1, yuvarla(66 ms · hız / aralık)); 10 ms ve 1× için 7.</summary>
    public int BatchSize => Math.Max(1, (int)Math.Round(BatchWallMs * Speed / _intervalMs, MidpointRounding.AwayFromZero));

    /// <summary>
    /// n. karenin (ilk kare 0) vadesi, etkin (duraklamasız) ms cinsinden. Karenin simülasyon zamanı süreyi geçemez; süre
    /// aralığın tam katı değilse son kare tam sürede gider.
    /// </summary>
    public double DueMs(long frameIndex)
    {
        double frame = Math.Min(frameIndex, _lastFrameS * 1000.0 / _intervalMs);
        return _anchorMs + (frame - _anchorFrame) * _intervalMs / Speed;
    }

    /// <summary>Hızı değiştirir; o ana kadar oynatılan kısım eski hızla kalır.</summary>
    public void ChangeSpeed(double speedFactor, double nowMs)
    {
        if (speedFactor == Speed) return;
        _anchorFrame += (nowMs - _anchorMs) * Speed / _intervalMs;
        _anchorMs = nowMs;
        Speed = speedFactor;
    }
}
