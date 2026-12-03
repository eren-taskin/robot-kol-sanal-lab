using System.Collections.Generic;
using System.Windows.Forms;
using ScottPlot.WinForms;

namespace RobotArmLab.Forms;

/// <summary>
/// Alttaki ayrıntı sekmelerinin grafikleri: hızlar q̇, torklar τ (kesikli: kontrolcünün komutu), enerji
/// (T, V, T + V) ve yük kestirimi (gerçek yük ile PS-STSMC'nin kestirimi m̂). Üstteki üç grafikle aynı veriyi (PlotData) okur; yalnız görünen sekme yeniden çizilir.
/// </summary>
public class DetailPlots
{
    private readonly List<FormsPlot> plots = new List<FormsPlot>();
    private readonly List<ScottPlot.Plottables.Scatter> closedLoopLines = new List<ScottPlot.Plottables.Scatter>();
    private ScottPlot.Plottables.Scatter estimateLine;

    /// <summary>Dört grafiği kurar ve verilen sayfa değiştiriciye birer sayfa olarak ekler.</summary>
    public DetailPlots(PlotData data, PageSwitcher tabs)
    {
        FormsPlot speeds = Add(tabs, "Hızlar q̇", "q̇ (°/s)");
        for (int i = 0; i < 4; i++)
            PlotStyle.Line(speeds, data.Time, data.Series[PlotData.SpeedSeries + i], "q̇" + (i + 1), i, false);
        FormsPlot torques = Add(tabs, "Torklar τ", "τ (N·m)");
        for (int i = 0; i < 4; i++)
            PlotStyle.Line(torques, data.Time, data.Series[PlotData.TorqueSeries + i], "τ" + (i + 1), i, false);
        for (int i = 0; i < 4; i++)
            closedLoopLines.Add(PlotStyle.Line(torques, data.Time, data.Series[PlotData.TorqueCmdSeries + i], "τ" + (i + 1) + " " + Lang.T("komut"), i, true));
        FormsPlot energy = Add(tabs, "Enerji", Lang.T("enerji (J)"));
        string[] names = { Lang.T("T (kinetik)"), Lang.T("V (potansiyel)"), "T + V" };
        for (int i = 0; i < 3; i++)
            PlotStyle.Line(energy, data.Time, data.Series[PlotData.EnergySeries + i], names[i], i, false);
        FormsPlot payload = Add(tabs, "Yük kestirimi", Lang.T("yük (kg)"));
        PlotStyle.Line(payload, data.Time, data.Series[PlotData.PayloadSeries], Lang.T("gerçek yük"), 0, false);
        estimateLine = PlotStyle.Line(payload, data.Time, data.Series[PlotData.PayloadEstimateSeries], Lang.T("m̂ (kestirim)"), 1, true);
        SetClosedLoop(false);
        SetEstimating(false);
    }

    /// <summary>Kestirim çizgisini yalnız yükü kestiren kontrolcüde (PS-STSMC) gösterir.</summary>
    public void SetEstimating(bool estimating)
    {
        estimateLine.IsVisible = estimating;
    }

    /// <summary>Tork komutu çizgilerini kapalı çevrimde gösterir, açık çevrimde gizler.</summary>
    public void SetClosedLoop(bool closedLoop)
    {
        for (int k = 0; k < closedLoopLines.Count; k++)
            closedLoopLines[k].IsVisible = closedLoop;
    }

    /// <summary>Seçili sayfa bu grafiklerden biriyse onu eksenleri verilere uydurarak yeniden çizer.</summary>
    public void RefreshVisible(PageSwitcher tabs)
    {
        for (int k = 0; k < plots.Count; k++)
        {
            if (tabs.SelectedPage != plots[k])
                continue;
            plots[k].Plot.Axes.AutoScale();
            plots[k].Refresh();
        }
    }

    private FormsPlot Add(PageSwitcher tabs, string title, string yLabel)
    {
        FormsPlot plot = PlotStyle.Create(yLabel);
        tabs.AddPage(title, plot);
        plots.Add(plot);
        return plot;
    }
}
