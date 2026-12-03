using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// Sahnenin üstündeki durum şeridi: solda renkli bir nokta ve görev durumu (ör. "PD+G · yerçekimi ileri besleme
/// açık · taşıyor"). Nokta yeşil (olağan), turuncu (ileri besleme kapalı), kırmızı (hata) veya gridir (boşta).
/// Metin ve tür Core'daki LiveReadout'tan gelir.
/// </summary>
public class StatusChip : Control
{
    private StatusKind kind = StatusKind.Idle;

    /// <summary>Titremesiz çizim için çift tamponlamayı açar.</summary>
    public StatusChip()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        Height = 34;
        Font = Theme.BodyBold;
        BackColor = Theme.Panel;
        ForeColor = Theme.Ink;
    }

    /// <summary>Durumu ve metni değiştirir; yalnız bir şey değiştiyse yeniden çizer.</summary>
    public void Set(StatusKind newKind, string text)
    {
        if (newKind == kind && text == Text)
            return;
        kind = newKind;
        Text = text;
        Invalidate();
    }

    /// <summary>Hap biçimli çerçeve, renkli nokta ve metin çizer.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color dot = kind == StatusKind.Good ? Theme.Good : kind == StatusKind.Warn ? Theme.Warn
            : kind == StatusKind.Fault ? Theme.Crit : Theme.Idle;
        Size text = TextRenderer.MeasureText(Text, Font);
        Rectangle pill = new Rectangle(6, 5, System.Math.Min(Width - 12, text.Width + 36), Height - 10);
        using (GraphicsPath path = Rounded(pill, pill.Height / 2))
        using (SolidBrush fill = new SolidBrush(Theme.Panel2))
        using (Pen border = new Pen(Theme.Line))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }
        using (SolidBrush halo = new SolidBrush(Color.FromArgb(70, dot)))
            g.FillEllipse(halo, pill.X + 6, pill.Y + pill.Height / 2 - 9, 18, 18);   // noktanın çevresinde yumuşak ışık
        using (SolidBrush b = new SolidBrush(dot))
            g.FillEllipse(b, pill.X + 10, pill.Y + pill.Height / 2 - 5, 10, 10);
        Rectangle textBox = new Rectangle(pill.X + 26, pill.Y, pill.Width - 30, pill.Height);
        TextRenderer.DrawText(g, Text, Font, textBox, Theme.Ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }

    private static GraphicsPath Rounded(Rectangle r, int radius)
    {
        GraphicsPath p = new GraphicsPath();
        int d = 2 * radius;
        p.AddArc(r.X, r.Y, d, d, 90, 180);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 180);
        p.CloseFigure();
        return p;
    }
}
