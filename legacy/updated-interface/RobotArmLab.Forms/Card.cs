using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Yuvarlak köşeli kart: koyu zemin, ince kenar, solda renk geçişli bir şerit ve başlık. İçerik, başlığın altındaki
/// alana Dock = Fill ile yerleşir (kartın Padding'i başlık yüksekliğini bırakır). Başlık boşsa başlık şeridi çizilmez.
/// </summary>
public class Card : Panel
{
    private const int TitleHeight = 34;

    /// <summary>Başlıktaki renk şeridinin iki ucu.</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color[] Accent { get; set; } = Theme.MainGradient;

    /// <summary>Başlığın sağında soluk renkle yazılan kısa açıklama.</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Subtitle { get; set; } = "";

    /// <summary>Titremesiz çizim; içerik için kenar boşlukları.</summary>
    public Card()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Panel;
        ForeColor = Theme.Ink;
        Padding = new Padding(10, TitleHeight + 4, 10, 10);
    }

    /// <summary>Başlık değişince (Text) içerik boşluğunu ayarlar.</summary>
    protected override void OnTextChanged(System.EventArgs e)
    {
        Padding = new Padding(10, Text.Length > 0 ? TitleHeight + 4 : 10, 10, 10);
        Invalidate();
        base.OnTextChanged(e);
    }

    /// <summary>Kartı çizer: dışta pencere zemini, içte yuvarlak kart, renk şeridi ve başlık.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : Theme.Background);
        RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (GraphicsPath path = Theme.Rounded(r, 12f))
        using (SolidBrush fill = new SolidBrush(Theme.Panel))
        using (Pen border = new Pen(Theme.Line))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }
        if (Text.Length == 0)
            return;
        RectangleF bar = new RectangleF(12f, 11f, 4f, 16f);
        using (LinearGradientBrush b = Theme.Gradient(bar, Accent[0], Accent[1], 90f))
            g.FillRectangle(b, bar);
        TextRenderer.DrawText(g, Text, Theme.Title, new Point(22, 8), Theme.Ink);
        int w = TextRenderer.MeasureText(Text, Theme.Title).Width;
        TextRenderer.DrawText(g, Subtitle, Theme.Body, new Point(28 + w, 11), Theme.Muted);
    }
}
