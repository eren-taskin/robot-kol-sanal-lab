using System.Collections.Generic;
using System.Drawing;
using ScottPlot.WinForms;

namespace RobotArmLab.Forms;

/// <summary>
/// Bütün grafiklerin ortak görünümü (temanın zemini ve ızgarası, tutarlı yazı boyu) ve çizgi ekleme yardımcısı.
/// Seri renkleri Theme.Series'ten gelir: q1 mavi, q2 turuncu, q3 yeşil, q4 hardal; referanslar aynı renkte kesikli.
/// </summary>
public static class PlotStyle
{
    /// <summary>Boş bir grafik kurar (temanın renkleriyle): eksen etiketleri, yazı boyları, renkler, sağda açıklama kutusu.</summary>
    public static FormsPlot Create(string yLabel)
    {
        FormsPlot p = new FormsPlot();
        p.Dock = System.Windows.Forms.DockStyle.Fill;
        p.Plot.FigureBackground.Color = Theme.ToPlot(Theme.Panel);
        p.Plot.DataBackground.Color = Theme.ToPlot(Theme.PlotBackground);
        p.Plot.Grid.MajorLineColor = Theme.ToPlot(Theme.PlotGrid);
        p.Plot.Axes.Color(Theme.ToPlot(Theme.Muted));
        p.Plot.Axes.FrameColor(Theme.ToPlot(Theme.Line));
        p.Plot.Legend.BackgroundColor = Theme.ToPlot(Theme.Panel2);
        p.Plot.Legend.FontColor = Theme.ToPlot(Theme.Ink);
        p.Plot.Legend.OutlineColor = Theme.ToPlot(Theme.Line);
        p.Plot.XLabel("t (s)", 12);
        p.Plot.YLabel(yLabel, 12);
        p.Plot.Axes.Bottom.TickLabelStyle.FontSize = 11;
        p.Plot.Axes.Left.TickLabelStyle.FontSize = 11;
        p.Plot.ShowLegend(ScottPlot.Edge.Right);   // açıklama kutusu grafiğin dışında, çizgilerin üstüne binmez
        p.Plot.Legend.FontSize = 11;
        return p;
    }

    /// <summary>Grafiğe bir çizgi ekler: x zaman listesi, y verilen seri, renk seri sırasından (colorIndex).</summary>
    public static ScottPlot.Plottables.Scatter Line(FormsPlot plot, List<double> time, List<double> values, string name,
        int colorIndex, bool dashed)
    {
        ScottPlot.Plottables.Scatter line = plot.Plot.Add.ScatterLine(time, values);
        line.LegendText = name;
        line.LineWidth = dashed ? 1.5f : 2f;
        line.Color = Theme.ToPlot(Theme.Series[colorIndex % Theme.Series.Length]);
        if (dashed)
            line.LinePattern = ScottPlot.LinePattern.Dashed;
        return line;
    }
}
