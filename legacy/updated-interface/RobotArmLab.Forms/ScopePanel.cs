using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using ScottPlot.WinForms;

namespace RobotArmLab.Forms;

/// <summary>
/// Hocanın sayfasındaki gibi sekmesiz, alt alta üç grafik: eklem açıları ve referansları, takip hatası, uç konumu.
/// Fare bir grafiğin üstünde gezinince üç grafikte aynı t anında dikey bir imleç çizilir ve her grafiğin başlık
/// şeridinde o andaki değerler yazar; fare çıkınca başlıklar son değerleri gösterir.
/// </summary>
public class ScopePanel : UserControl
{
    private static readonly string[] Titles = { "Eklem açıları q (kesikli: referans)", "Takip hatası e = q_ref − q", "Uç konumu" };

    private readonly PlotData data;
    private readonly FormsPlot[] plots = new FormsPlot[3];
    private readonly Label[] values = new Label[3];
    private readonly ScottPlot.Plottables.VerticalLine[] cursors = new ScottPlot.Plottables.VerticalLine[3];
    private readonly List<ScottPlot.Plottables.Scatter> closedLoopLines = new List<ScottPlot.Plottables.Scatter>();
    private double cursorT = double.NaN;   // fare imlecinin zamanı, s (NaN: fare grafiklerin dışında)

    /// <summary>Üç grafiği kurar; çizgiler data'daki listeleri doğrudan okur.</summary>
    public ScopePanel(PlotData data)
    {
        this.data = data;
        TableLayoutPanel table = new TableLayoutPanel();
        table.Dock = DockStyle.Fill;
        table.RowCount = 3;
        for (int k = 0; k < 3; k++)
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
        string[] yLabels = { "q (°)", "e (°)", Lang.T("konum (m)") };
        for (int k = 0; k < 3; k++)
        {
            plots[k] = PlotStyle.Create(yLabels[k]);
            table.Controls.Add(Scope(k), 0, k);
        }
        string[] q = { Lang.T("q1 taban"), Lang.T("q2 omuz"), Lang.T("q3 dirsek"), Lang.T("q4 bilek") };
        for (int i = 0; i < 4; i++)
            PlotStyle.Line(plots[0], data.Time, data.Series[PlotData.AngleSeries + i], q[i], i, false);
        for (int i = 0; i < 4; i++)
            closedLoopLines.Add(PlotStyle.Line(plots[0], data.Time, data.Series[PlotData.AngleRefSeries + i], "", i, true));
        for (int i = 0; i < 4; i++)
            PlotStyle.Line(plots[1], data.Time, data.Series[PlotData.ErrorSeries + i], "e" + (i + 1), i, false);
        // Uç hatası milimetredir; derece cinsinden eklem hatalarını ezmesin diye sağdaki ayrı eksende çizilir.
        ScottPlot.Plottables.Scatter tool = PlotStyle.Line(plots[1], data.Time, data.Series[PlotData.ToolErrorSeries], Lang.T("uç (mm, sağ)"), 4, false);
        tool.Axes.YAxis = plots[1].Plot.Axes.Right;
        plots[1].Plot.Axes.Right.Label.Text = Lang.T("uç hatası (mm)");
        string[] xyz = { "x", "y", "z" };
        for (int i = 0; i < 3; i++)
            PlotStyle.Line(plots[2], data.Time, data.Series[PlotData.ToolSeries + i], xyz[i], i, false);
        Controls.Add(table);
        SetClosedLoop(false);
    }

    /// <summary>Referans çizgilerini kapalı çevrimde gösterir, açık çevrimde gizler.</summary>
    public void SetClosedLoop(bool closedLoop)
    {
        for (int k = 0; k < closedLoopLines.Count; k++)
            closedLoopLines[k].IsVisible = closedLoop;
    }

    /// <summary>Üç grafiği eksenleri verilere uydurarak yeniden çizer ve başlıklardaki değerleri yeniler.</summary>
    public void RefreshAll()
    {
        for (int k = 0; k < 3; k++)
        {
            plots[k].Plot.Axes.AutoScale();
            plots[k].Refresh();
        }
        ShowValues();
    }

    // Bir grafik kutusu: üstte başlık ve değer şeridi, altında grafik. Fare olayları imleci yönetir.
    private Control Scope(int k)
    {
        Panel box = new Panel();
        box.Dock = DockStyle.Fill;
        box.Margin = new Padding(0, 0, 0, 6);
        box.BackColor = Theme.Panel;
        Panel header = new Panel();
        header.Dock = DockStyle.Top;
        header.Height = 24;
        header.BackColor = Theme.Panel;
        Label title = new Label();
        title.Text = Titles[k];
        title.Font = Theme.BodyBold;
        title.ForeColor = Theme.Accent;
        title.AutoSize = true;
        title.Dock = DockStyle.Left;
        title.Padding = new Padding(6, 4, 8, 0);
        values[k] = new Label();
        values[k].Dock = DockStyle.Fill;
        values[k].Font = Theme.Body;
        values[k].ForeColor = Theme.Muted;
        values[k].TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        values[k].AutoEllipsis = true;
        header.Controls.Add(values[k]);
        header.Controls.Add(title);
        cursors[k] = plots[k].Plot.Add.VerticalLine(0);
        cursors[k].Color = Theme.ToPlot(Theme.Muted);
        cursors[k].LineWidth = 1;
        cursors[k].IsVisible = false;
        plots[k].MouseMove += delegate (object sender, MouseEventArgs e) { MoveCursor((FormsPlot)sender, e); };
        plots[k].MouseLeave += delegate (object sender, EventArgs e) { HideCursor(); };
        box.Controls.Add(plots[k]);
        box.Controls.Add(header);
        return box;
    }

    // Farenin altındaki zamanı bulur ve üç grafikte de imleci oraya taşır.
    private void MoveCursor(FormsPlot source, MouseEventArgs e)
    {
        float scale = source.DisplayScale;
        ScottPlot.Coordinates c = source.Plot.GetCoordinates(new ScottPlot.Pixel(e.X / scale, e.Y / scale));
        int n = data.IndexNear(c.X);
        if (n < 0)
            return;
        cursorT = data.Time[n];
        for (int k = 0; k < 3; k++)
        {
            cursors[k].X = cursorT;
            cursors[k].IsVisible = true;
            plots[k].Refresh();
        }
        ShowValues();
    }

    private void HideCursor()
    {
        cursorT = double.NaN;
        for (int k = 0; k < 3; k++)
        {
            cursors[k].IsVisible = false;
            plots[k].Refresh();
        }
        ShowValues();
    }

    // Başlık şeritleri: imleç varsa imlecin anındaki, yoksa son noktadaki değerler.
    private void ShowValues()
    {
        int n = double.IsNaN(cursorT) ? data.Time.Count - 1 : data.IndexNear(cursorT);
        if (n < 0)
            return;
        CultureInfo tr = CultureInfo.CurrentCulture;
        string t = Lang.T(double.IsNaN(cursorT) ? "son · " : "imleç · ") + "t = " + data.Time[n].ToString("0.000", tr) + " s   ";
        values[0].Text = t + Four(PlotData.AngleSeries, n, "q", "°", "0.0");
        values[1].Text = t + Four(PlotData.ErrorSeries, n, "e", "°", "0.000") + "   " + Lang.T("uç") + " "
            + data.Series[PlotData.ToolErrorSeries][n].ToString("0.00", tr) + " mm";
        values[2].Text = t + "x " + Mm(PlotData.ToolSeries, n) + "   y " + Mm(PlotData.ToolSeries + 1, n)
            + "   z " + Mm(PlotData.ToolSeries + 2, n) + " mm";
    }

    private string Four(int first, int n, string name, string unit, string format)
    {
        string s = "";
        for (int i = 0; i < 4; i++)
            s += name + (i + 1) + " " + data.Series[first + i][n].ToString(format, CultureInfo.CurrentCulture) + unit + "   ";
        return s.TrimEnd();
    }

    private string Mm(int series, int n)
    {
        return (data.Series[series][n] * 1000.0).ToString("0.0", CultureInfo.CurrentCulture);
    }
}
