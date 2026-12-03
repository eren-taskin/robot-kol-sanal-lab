using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using WpfColor = System.Windows.Media.Color;

namespace RobotArmLab.Forms;

/// <summary>
/// Arayüzün bütün renkleri, renk geçişleri ve yazı tipleri tek yerde. İki tema vardır: koyu (lacivert zemin) ve
/// açık (açık gri zemin, beyaz kartlar); <see cref="Use"/> birini yükler (paletler Theme.Palettes.cs'tedir).
/// Vurgular mordan camgöbeğine geçen renk geçişleridir; eklem serileri q1 mavi, q2 turuncu, q3 yeşil, q4 sarıdır.
/// Denetimler renkleri kurulurken okur; tema değişince pencere yeniden kurulur (bkz. Program).
/// </summary>
public static partial class Theme
{
    /// <summary>Koyu tema mı.</summary>
    public static bool Dark { get; private set; }

    /// <summary>Pencere zemini.</summary>
    public static Color Background { get; private set; }

    /// <summary>Kart zemini.</summary>
    public static Color Panel { get; private set; }

    /// <summary>Kartların içindeki ikinci katman (giriş kutuları, başlık şeritleri, okuma kutuları).</summary>
    public static Color Panel2 { get; private set; }

    /// <summary>Ana yazı rengi.</summary>
    public static Color Ink { get; private set; }

    /// <summary>İkincil yazı rengi (etiketler).</summary>
    public static Color Muted { get; private set; }

    /// <summary>Çizgi ve kenar rengi.</summary>
    public static Color Line { get; private set; }

    /// <summary>Yazı vurgusu (başlıklar, bilgi metinleri).</summary>
    public static Color Accent { get; private set; }

    /// <summary>Renk geçişinin iki ucu: mor ve camgöbeği.</summary>
    public static Color AccentA { get; private set; }

    /// <summary>Renk geçişinin camgöbeği ucu.</summary>
    public static Color AccentB { get; private set; }

    /// <summary>Durum renkleri: olağan, uyarı, hata, boşta.</summary>
    public static Color Good { get; private set; }

    /// <summary>Uyarı rengi.</summary>
    public static Color Warn { get; private set; }

    /// <summary>Hata rengi.</summary>
    public static Color Crit { get; private set; }

    /// <summary>Boşta rengi.</summary>
    public static Color Idle { get; private set; }

    /// <summary>Grafik veri alanının zemini ve ızgara rengi.</summary>
    public static Color PlotBackground { get; private set; }

    /// <summary>Grafik ızgara rengi.</summary>
    public static Color PlotGrid { get; private set; }

    /// <summary>Başlık çubuğunun renk geçişi (soldan sağa).</summary>
    public static Color[] Header { get; private set; }

    /// <summary>Eklem serilerinin renkleri (q1..q4) ve x, y, z için ilk üçü; beşincisi uç hatası.</summary>
    public static Color[] Series { get; private set; }

    /// <summary>Düğme renk geçişleri: başlat (yeşil→camgöbeği), duraklat (sarı→turuncu), nötr (gri), sıcak (turuncu→pembe), ana (mor→camgöbeği).</summary>
    public static Color[] GoGradient { get; private set; }

    /// <summary>Duraklat düğmesinin renk geçişi.</summary>
    public static Color[] PauseGradient { get; private set; }

    /// <summary>Nötr düğmelerin renk geçişi.</summary>
    public static Color[] NeutralGradient { get; private set; }

    /// <summary>Sıcak (turuncu→pembe) renk geçişi.</summary>
    public static Color[] HotGradient { get; private set; }

    /// <summary>Ana (mor→camgöbeği) renk geçişi.</summary>
    public static Color[] MainGradient { get; private set; }

    /// <summary>3B sahne renkleri: uzuvlar, masa, alanlar, blok, kâğıt, mürekkep, hedef, kılavuz, iz, yük, top, pota, kalem, ızgara, arka plan,
    /// kapı ahşabı ve tutamak metali.</summary>
    public static WpfColor ArmLight, ArmDark, Table, Pad, PadB, Block, Paper, InkLine, Target, Guide, Trail, Payload, Ball, Rim, Pen,
        GridGlow, SceneTop, SceneBottom, Wood, Metal;

    /// <summary>Gövde yazı tipi.</summary>
    public static readonly Font Body = new Font("Segoe UI", 9.75f);

    /// <summary>Kalın gövde yazı tipi (bölüm başlıkları, düğmeler).</summary>
    public static readonly Font BodyBold = new Font("Segoe UI Semibold", 9.75f);

    /// <summary>Kart başlığı yazı tipi.</summary>
    public static readonly Font Title = new Font("Segoe UI Semibold", 11.5f);

    /// <summary>Pencere başlığı yazı tipi.</summary>
    public static readonly Font Hero = new Font("Segoe UI Semibold", 16f);

    /// <summary>Sayılar için eş aralıklı yazı tipi.</summary>
    public static readonly Font Mono = new Font("Consolas", 12f, FontStyle.Bold);

    /// <summary>Dar kutulardaki sayılar için küçük eş aralıklı yazı tipi.</summary>
    public static readonly Font MonoSmall = new Font("Consolas", 10.5f, FontStyle.Bold);

    static Theme()
    {
        Use(true);
    }

    /// <summary>Koyu (true) veya açık (false) temayı yükler.</summary>
    public static void Use(bool dark)
    {
        Dark = dark;
        Common();
        if (dark)
            DarkPalette();
        else
            LightPalette();
    }

    /// <summary>3B parçalar için parlak (yansımalı) bir malzeme.</summary>
    public static Material Material(WpfColor c)
    {
        return MaterialHelper.CreateMaterial(new System.Windows.Media.SolidColorBrush(c), 60.0, (byte)255, true);
    }

    /// <summary>Kendi ışığını yayıyormuş gibi parlayan malzeme (alanlar, hedef, kalem).</summary>
    public static Material Glow(WpfColor c)
    {
        MaterialGroup g = new MaterialGroup();
        g.Children.Add(new DiffuseMaterial(new System.Windows.Media.SolidColorBrush(c)));
        g.Children.Add(new EmissiveMaterial(new System.Windows.Media.SolidColorBrush(WpfColor.FromArgb(110, c.R, c.G, c.B))));
        return g;
    }

    /// <summary>Bir WinForms rengini WPF rengine çevirir.</summary>
    public static WpfColor ToWpf(Color c)
    {
        return Wpf(c.R, c.G, c.B);
    }

    /// <summary>Bir WPF rengini WinForms rengine çevirir.</summary>
    public static Color ToDrawing(WpfColor c)
    {
        return Color.FromArgb(c.A, c.R, c.G, c.B);
    }

    /// <summary>Bir WinForms rengini ScottPlot rengine çevirir.</summary>
    public static ScottPlot.Color ToPlot(Color c)
    {
        return new ScottPlot.Color(c.R, c.G, c.B);
    }

    /// <summary>Köşeleri yuvarlatılmış dikdörtgen yolu.</summary>
    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        GraphicsPath p = new GraphicsPath();
        float d = System.Math.Max(1f, System.Math.Min(2f * radius, System.Math.Min(r.Width, r.Height)));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>İki renk arasında renk geçişli fırça (angle derece; 0 soldan sağa).</summary>
    public static LinearGradientBrush Gradient(RectangleF r, Color a, Color b, float angle)
    {
        RectangleF safe = new RectangleF(r.X, r.Y, System.Math.Max(1f, r.Width), System.Math.Max(1f, r.Height));
        return new LinearGradientBrush(safe, a, b, angle);
    }

    /// <summary>Rengi açar (amount 0..1 beyaza doğru).</summary>
    public static Color Lighten(Color c, float amount)
    {
        return Color.FromArgb(c.A, (int)(c.R + (255 - c.R) * amount), (int)(c.G + (255 - c.G) * amount), (int)(c.B + (255 - c.B) * amount));
    }

    private static WpfColor Wpf(byte r, byte g, byte b)
    {
        return WpfColor.FromRgb(r, g, b);
    }
}
