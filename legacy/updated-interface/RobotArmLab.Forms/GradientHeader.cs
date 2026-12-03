using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Pencerenin üstündeki başlık çubuğu: koyu mordan koyu camgöbeğine renk geçişi, üstüne yumuşak bir ışık lekesi,
/// solda küçük bir kol simgesi, başlık ve alt başlık. Düğmeler ve diğer denetimler sağ tarafa yerleştirilir.
/// </summary>
public class GradientHeader : Panel
{
    /// <summary>Alt başlık (başlığın altında soluk yazı).</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Subtitle { get; set; } = "";

    private readonly Image logo = LoadLogo();

    /// <summary>Titremesiz çizim.</summary>
    public GradientHeader()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw, true);
        ForeColor = Color.White;
    }

    /// <summary>Renk geçişini, ışık lekesini, simgeyi ve yazıları çizer.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = ClientRectangle;
        using (LinearGradientBrush b = Theme.Gradient(r, Theme.Header[0], Theme.Header[1], 0f))
            g.FillRectangle(b, r);
        using (GraphicsPath glow = new GraphicsPath())
        {
            glow.AddEllipse(-r.Width * 0.1f, -r.Height * 1.6f, r.Width * 0.6f, r.Height * 3.2f);
            using (PathGradientBrush pb = new PathGradientBrush(glow))
            {
                pb.CenterColor = Color.FromArgb(70, 0x8b, 0x5c, 0xf6);
                pb.SurroundColors = new Color[] { Color.FromArgb(0, 0x8b, 0x5c, 0xf6) };
                g.FillPath(pb, glow);
            }
        }
        using (LinearGradientBrush line = Theme.Gradient(new RectangleF(0, r.Bottom - 2, r.Width, 2), Theme.AccentA, Theme.AccentB, 0f))
            g.FillRectangle(line, 0, r.Bottom - 2, r.Width, 2);
        if (logo != null)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(logo, 14, r.Height / 2 - 22, 44, 44);
        }
        else
            DrawLogo(g, 18, r.Height / 2 - 16);
        TextRenderer.DrawText(g, Text, Theme.Hero, new Point(62, r.Height / 2 - 24), Color.White);
        TextRenderer.DrawText(g, Subtitle, Theme.Body, new Point(64, r.Height / 2 + 4), Color.FromArgb(200, 220, 230, 255));
    }

    /// <summary>Uygulama logosu (Assets/Logo/logo64.png); bulunamazsa null (yerine basit simge çizilir).</summary>
    public static Image LoadLogo()
    {
        string path = System.IO.Path.Combine(System.AppContext.BaseDirectory, "Assets", "Logo", "logo64.png");
        return System.IO.File.Exists(path) ? Image.FromFile(path) : null;
    }

    /// <summary>Pencere simgesi (Assets/Logo/app.ico); bulunamazsa null.</summary>
    public static Icon LoadIcon()
    {
        string path = System.IO.Path.Combine(System.AppContext.BaseDirectory, "Assets", "Logo", "app.ico");
        return System.IO.File.Exists(path) ? new Icon(path) : null;
    }

    // Yedek kol simgesi: renk geçişli yuvarlak kare içinde iki uzuv ve üç eklem.
    private static void DrawLogo(Graphics g, int x, int y)
    {
        RectangleF box = new RectangleF(x, y, 32, 32);
        using (GraphicsPath p = Theme.Rounded(box, 9f))
        using (LinearGradientBrush b = Theme.Gradient(box, Theme.AccentA, Theme.AccentB, 45f))
            g.FillPath(b, p);
        using (Pen link = new Pen(Color.White, 3f))
        {
            link.StartCap = link.EndCap = LineCap.Round;
            g.DrawLine(link, x + 9, y + 25, x + 13, y + 11);
            g.DrawLine(link, x + 13, y + 11, x + 24, y + 15);
        }
        using (SolidBrush dot = new SolidBrush(Color.White))
        {
            g.FillEllipse(dot, x + 6, y + 22, 7, 7);
            g.FillEllipse(dot, x + 10, y + 8, 6, 6);
            g.FillEllipse(dot, x + 21, y + 12, 6, 6);
        }
    }
}
