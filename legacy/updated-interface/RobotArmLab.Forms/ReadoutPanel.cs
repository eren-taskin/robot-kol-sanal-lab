using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// Sahnenin altındaki canlı okuma şeridi: uç konumu (x, y, z), omuz hatası, omuz torku, nesne (blok, top, kapı ...),
/// görev aşaması ve (yalnız PS-STSMC'de) yük kestirimi m̂ ile kazanç ölçeği γ. Her biri üstünde kendi renk geçişi olan
/// bir <see cref="StatTile"/>'dır. Sayılar Core'daki LiveReadout'tan gelir.
/// </summary>
public class ReadoutPanel : UserControl
{
    private const int EstimateTile = 5;   // yük kestirimi kutusu; kestiren kontrolcü yoksa sütunu daralır, gizlenir
    private static readonly string[] Captions = { "Uç konumu x; y; z", "Omuz hatası", "Omuz torku", "Nesne (blok / top / kapı)", "Görev aşaması",
        "m̂ / gerçek yük; γ" };
    private static readonly float[] Widths = { 20f, 16f, 18f, 25f, 21f, 0f };   // sütun genişlikleri, % (nesne metni en uzunu)
    private static readonly float[] WidthsWithEstimate = { 18f, 11f, 14f, 23f, 17f, 17f };

    private readonly StatTile[] tiles = new StatTile[Captions.Length];
    private readonly TableLayoutPanel table = new TableLayoutPanel();
    private bool estimating = true;   // ilk Show'da düzen kurulsun diye

    /// <summary>Altı okuma kutusunu yan yana kurar; her birinin şeridi başka renktedir.</summary>
    public ReadoutPanel()
    {
        Height = 76;
        BackColor = Theme.Panel;
        Color[][] colors = { Theme.MainGradient, Theme.PauseGradient, Theme.HotGradient, Theme.GoGradient,
            new Color[] { Theme.AccentB, Theme.AccentA }, new Color[] { Theme.AccentA, Theme.AccentB } };
        table.Dock = DockStyle.Fill;
        table.ColumnCount = Captions.Length;
        table.RowCount = 1;
        table.BackColor = Theme.Panel;
        for (int k = 0; k < Captions.Length; k++)
        {
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, Widths[k]));
            tiles[k] = new StatTile();
            tiles[k].Caption = Lang.T(Captions[k]);
            tiles[k].Colors = colors[k];
            tiles[k].Dock = DockStyle.Fill;
            tiles[k].Margin = new Padding(2);
            table.Controls.Add(tiles[k], k, 0);
        }
        Controls.Add(table);
        SetEstimating(false);
    }

    /// <summary>Okumaları yazar. Açık çevrimde omuz hatası tanımsızdır ("—").</summary>
    public void Show(LiveReadout r)
    {
        CultureInfo tr = CultureInfo.CurrentCulture;
        tiles[0].Value = Mm(r.Tool.X) + "; " + Mm(r.Tool.Y) + "; " + Mm(r.Tool.Z) + " mm";
        tiles[1].Value = double.IsNaN(r.ShoulderErrorRad) ? "—"
            : (r.ShoulderErrorRad * 180.0 / System.Math.PI).ToString("0.00", tr) + "°";
        tiles[2].Value = r.ShoulderTorqueNm.ToString("0.000", tr) + " N·m";
        tiles[3].Value = Lang.Phrase(r.BlockText);
        tiles[4].Value = Lang.Phrase(r.Phase);
        SetEstimating(!double.IsNaN(r.EstimatedPayloadKg));
        if (estimating)
            tiles[EstimateTile].Value = r.EstimatedPayloadKg.ToString("0.000", tr) + " / " + r.TruePayloadKg.ToString("0.000", tr)
                + " kg; γ " + r.GainScale.ToString("0.00", tr);
    }

    // Kestirim kutusunu açar ya da kapatır; sütun genişlikleri buna göre değişir.
    private void SetEstimating(bool on)
    {
        if (on == estimating)
            return;
        estimating = on;
        float[] w = on ? WidthsWithEstimate : Widths;
        table.SuspendLayout();
        for (int k = 0; k < Captions.Length; k++)
            table.ColumnStyles[k].Width = w[k];
        tiles[EstimateTile].Visible = on;
        table.ResumeLayout();
    }

    private static string Mm(double m)
    {
        return (m * 1000.0).ToString("0.0", CultureInfo.CurrentCulture);
    }
}
