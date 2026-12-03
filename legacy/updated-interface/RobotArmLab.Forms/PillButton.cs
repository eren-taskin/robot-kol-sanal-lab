using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Hap biçimli, renk geçişli düğme. Fare üstüne gelince açılır, basılınca koyulaşır; devre dışıyken soluk görünür.
/// Renk geçişinin iki ucu <see cref="Colors"/> ile verilir (Theme'deki hazır geçişlerden biri).
/// </summary>
public class PillButton : Control
{
    private bool hover, pressed;

    /// <summary>Renk geçişinin iki ucu (soldan sağa).</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color[] Colors { get; set; } = Theme.MainGradient;

    /// <summary>Titremesiz çizim ve odak çerçevesiz düğme.</summary>
    public PillButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        ForeColor = Color.White;
        Font = Theme.BodyBold;
        Cursor = Cursors.Hand;
        Size = new Size(110, 34);
    }

    /// <summary>Yazıyı, renk geçişini ve genişliği (yükseklik 36 piksel) tek seferde ayarlar.</summary>
    public void Configure(string text, Color[] colors, int width)
    {
        Text = text;
        Colors = colors;
        Size = new Size(width, 36);
        Margin = new Padding(0, 0, 8, 0);
    }

    /// <summary>Düğmeyi çizer: gölge, renk geçişi, üstte ince parlama, ortada yazı.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF r = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
        float amount = !Enabled ? -0.45f : pressed ? -0.15f : hover ? 0.15f : 0f;
        Color a = Shade(Colors[0], amount), b = Shade(Colors[1], amount);
        using (GraphicsPath shadow = Theme.Rounded(new RectangleF(r.X, r.Y + 2f, r.Width, r.Height), r.Height / 2f))
        using (SolidBrush sb = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            g.FillPath(sb, shadow);
        using (GraphicsPath path = Theme.Rounded(r, r.Height / 2f))
        using (LinearGradientBrush fill = Theme.Gradient(r, a, b, 0f))
        using (Pen shine = new Pen(Color.FromArgb(hover ? 120 : 60, 255, 255, 255)))
        {
            g.FillPath(fill, path);
            g.DrawPath(shine, path);
        }
        Color text = Enabled ? ForeColor : Color.FromArgb(160, ForeColor);
        TextRenderer.DrawText(g, Text, Font, Rectangle.Round(r), text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    /// <summary>Fare girince parlar.</summary>
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }

    /// <summary>Fare çıkınca söner.</summary>
    protected override void OnMouseLeave(EventArgs e) { hover = pressed = false; Invalidate(); base.OnMouseLeave(e); }

    /// <summary>Basılınca koyulaşır.</summary>
    protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }

    /// <summary>Bırakılınca eski hâline döner.</summary>
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

    /// <summary>Etkinlik değişince yeniden çizer.</summary>
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    // amount > 0 açar, < 0 koyulaştırır.
    private static Color Shade(Color c, float amount)
    {
        if (amount >= 0f)
            return Theme.Lighten(c, amount);
        float k = 1f + amount;
        return Color.FromArgb(c.A, (int)(c.R * k), (int)(c.G * k), (int)(c.B * k));
    }
}
