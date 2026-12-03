using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Canlı okuma kutusu: yuvarlak köşeli koyu kutu, üstünde renk geçişli ince şerit, küçük başlık ve altında büyük,
/// eş aralıklı yazıyla değer. Değer değişmedikçe yeniden çizilmez.
/// </summary>
public class StatTile : Control
{
    private string caption = "";
    private string value = "";

    /// <summary>Üst şeridin renk geçişi.</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color[] Colors { get; set; } = Theme.MainGradient;

    /// <summary>Titremesiz çizim.</summary>
    public StatTile()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Panel;
    }

    /// <summary>Kutunun başlığı.</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Caption
    {
        get { return caption; }
        set { caption = value; Invalidate(); }
    }

    /// <summary>Gösterilen değer.</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Value
    {
        get { return value; }
        set
        {
            if (this.value == value)
                return;
            this.value = value;
            Invalidate();
        }
    }

    /// <summary>Kutuyu, şeridi, başlığı ve değeri çizer.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : Theme.Panel);
        RectangleF r = new RectangleF(2f, 2f, Width - 5f, Height - 5f);
        using (GraphicsPath path = Theme.Rounded(r, 10f))
        using (SolidBrush fill = new SolidBrush(Theme.Panel2))
            g.FillPath(fill, path);
        RectangleF bar = new RectangleF(r.X + 10f, r.Y + 6f, r.Width - 20f, 3f);
        using (GraphicsPath barPath = Theme.Rounded(bar, 1.5f))
        using (LinearGradientBrush b = Theme.Gradient(bar, Colors[0], Colors[1], 0f))
            g.FillPath(b, barPath);
        TextRenderer.DrawText(g, caption, Theme.Body, new Rectangle((int)r.X + 10, (int)r.Y + 12, (int)r.Width - 16, 20),
            Theme.Muted, TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(g, value, Theme.MonoSmall, new Rectangle((int)r.X + 10, (int)r.Y + 32, (int)r.Width - 14, (int)r.Height - 34),
            Theme.Ink, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
    }
}
