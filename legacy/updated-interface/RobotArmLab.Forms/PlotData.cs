using System;
using System.Collections.Generic;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Grafiklerin ortak verisi: zaman listesi ve her çizginin değer listesi. Örnekler 5 ms'de bir eklenir (çizim hızlı
/// kalsın diye). Bütün sayılar simülasyon örneklerinden gelir; burada yalnız birim çevrilir (rad → °).
/// Hem üstteki eşzamanlı grafikler (ScopePanel) hem alttaki ayrıntı grafikleri (DetailPlots) bu listeleri okur.
/// </summary>
public class PlotData
{
    private const double PlotIntervalS = 0.005;   // grafiğe 5 ms'de bir nokta eklenir
    private const double TimeToleranceS = 1e-9;   // örnek zamanları k·h toplamıdır; tam 5 ms yerine 4,999999 ms çıkabilir

    // Bütün çizgilerin değerleri tek bir "series" dizisinde tutulur. Her grup, dizide şu numaradan başlar:
    /// <summary>q1..q4, ° (4 seri).</summary>
    public const int AngleSeries = 0;
    /// <summary>q_ref1..4, ° (4).</summary>
    public const int AngleRefSeries = 4;
    /// <summary>q̇1..4, °/s (4).</summary>
    public const int SpeedSeries = 8;
    /// <summary>τ1..4, N·m (4).</summary>
    public const int TorqueSeries = 12;
    /// <summary>τ_cmd1..4, N·m (4).</summary>
    public const int TorqueCmdSeries = 16;
    /// <summary>Uç konumu x, y, z, m (3).</summary>
    public const int ToolSeries = 20;
    /// <summary>T, V, T + V, J (3).</summary>
    public const int EnergySeries = 23;
    /// <summary>e1..4, ° (4).</summary>
    public const int ErrorSeries = 26;
    /// <summary>Uç (takım) hatası, mm (1).</summary>
    public const int ToolErrorSeries = 30;
    /// <summary>Gerçek yük (tesisin yükü; al-bırakta tutucudaki blok dahil), kg (1).</summary>
    public const int PayloadSeries = 31;
    /// <summary>Kontrolcünün yük kestirimi m̂, kg (1; kestirim yoksa gerçek yük yazılır, çizgi gizlidir).</summary>
    public const int PayloadEstimateSeries = 32;
    /// <summary>Toplam seri sayısı.</summary>
    public const int SeriesCount = 33;

    private double lastPlottedTimeS = double.NegativeInfinity;

    /// <summary>Zamanlar, s.</summary>
    public List<double> Time { get; } = new List<double>();

    /// <summary>Seri değerleri; numaralar yukarıdaki sabitlerdir.</summary>
    public List<double>[] Series { get; } = new List<double>[SeriesCount];

    /// <summary>Kol parametreleri (uç hatası için ileri kinematik); MainForm Sıfırla'da günceller.</summary>
    public ArmParameters Parameters { get; set; } = ArmParameters.Default();

    /// <summary>Boş listeleri kurar.</summary>
    public PlotData()
    {
        for (int k = 0; k < SeriesCount; k++)
            Series[k] = new List<double>();
    }

    /// <summary>Bütün listeleri boşaltır (Sıfırla'da çağrılır).</summary>
    public void Clear()
    {
        Time.Clear();
        for (int k = 0; k < SeriesCount; k++)
            Series[k].Clear();
        lastPlottedTimeS = double.NegativeInfinity;
    }

    /// <summary>Yeni örnekleri ekler; birbirine 5 ms'den yakın örnekler atlanır.</summary>
    public void Append(List<SimulationSample> samples)
    {
        for (int n = 0; n < samples.Count; n++)
        {
            SimulationSample s = samples[n];
            if (s.TimeS < lastPlottedTimeS + PlotIntervalS - TimeToleranceS)
                continue;
            lastPlottedTimeS = s.TimeS;
            Time.Add(s.TimeS);
            double[] v = Values(s);
            for (int k = 0; k < SeriesCount; k++)
                Series[k].Add(v[k]);
        }
    }

    /// <summary>t'ye en yakın noktanın sırası (ikili arama); liste boşsa −1.</summary>
    public int IndexNear(double t)
    {
        if (Time.Count == 0)
            return -1;
        int lo = 0, hi = Time.Count - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (Time[mid] < t)
                lo = mid;
            else
                hi = mid;
        }
        return Math.Abs(Time[lo] - t) <= Math.Abs(Time[hi] - t) ? lo : hi;
    }

    // Bir örneğin 33 grafik değeri. Açık çevrimde referans yoktur: referans olarak q, komut olarak τ yazılır
    // (çizgiler gizlidir), hata 0 olur.
    private double[] Values(SimulationSample s)
    {
        double toDeg = 180.0 / Math.PI;
        bool closed = s.QRef != null;
        double[] v = new double[SeriesCount];
        for (int i = 0; i < 4; i++)
        {
            double qRef = closed ? s.QRef[i] : s.Q[i];
            v[AngleSeries + i] = s.Q[i] * toDeg;
            v[AngleRefSeries + i] = qRef * toDeg;
            v[SpeedSeries + i] = s.Qd[i] * toDeg;
            v[TorqueSeries + i] = s.Tau[i];
            v[TorqueCmdSeries + i] = closed ? s.TauCommand[i] : s.Tau[i];
            v[ErrorSeries + i] = (qRef - s.Q[i]) * toDeg;
        }
        v[ToolSeries] = s.ToolX;
        v[ToolSeries + 1] = s.ToolY;
        v[ToolSeries + 2] = s.ToolZ;
        v[EnergySeries] = s.KineticEnergyJ;
        v[EnergySeries + 1] = s.PotentialEnergyJ;
        v[EnergySeries + 2] = s.TotalEnergyJ;
        v[ToolErrorSeries] = closed ? ControlMetrics.ToolErrorMm(Parameters, s) : 0.0;
        v[PayloadSeries] = s.PayloadKg;
        v[PayloadEstimateSeries] = double.IsNaN(s.EstimatedPayloadKg) ? s.PayloadKg : s.EstimatedPayloadKg;
        return v;
    }
}
