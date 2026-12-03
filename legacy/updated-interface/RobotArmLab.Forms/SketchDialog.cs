using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Çizim tahtası penceresi: kullanıcı fareyle çizer, "Kola çizdir" ile pencere kapanır ve çizgiler kola verilir.
/// "Temizle" çizimi siler, "♥ Kalp" örnek bir kalp çizer (fareyle çizmek zor olursa sunum için).
/// </summary>
public class SketchDialog : Form
{
    private readonly SketchPad pad = new SketchPad();

    /// <summary>Pencereyi var olan çizimle kurar (çizim yoksa boş liste).</summary>
    public SketchDialog(List<double[]> existing)
    {
        Text = Lang.T("Çizim tahtası — kola çizdir");
        Size = new Size(960, 560);
        StartPosition = FormStartPosition.CenterParent;
        Icon = GradientHeader.LoadIcon();
        Label info = new Label();
        info.Text = Lang.T("Fareyle çizin. Kol her çizgiyi tutucusundaki kalemle masadaki kâğıda aynen çizer (alan 8 cm × 18 cm).");
        info.Dock = DockStyle.Top;
        info.Height = 34;
        info.Padding = new Padding(12, 10, 12, 0);
        info.ForeColor = Theme.Accent;
        pad.Dock = DockStyle.Fill;
        pad.Load(existing);
        FlowLayoutPanel buttons = new FlowLayoutPanel();
        buttons.Dock = DockStyle.Bottom;
        buttons.Height = 56;
        buttons.FlowDirection = FlowDirection.RightToLeft;
        buttons.Padding = new Padding(12, 10, 12, 0);
        buttons.Controls.Add(Button("✍  " + Lang.T("Kola çizdir"), Theme.MainGradient, 150, delegate { DialogResult = DialogResult.OK; }));
        buttons.Controls.Add(Button(Lang.T("Vazgeç"), Theme.NeutralGradient, 110, delegate { DialogResult = DialogResult.Cancel; }));
        buttons.Controls.Add(Button("♥  " + Lang.T("Kalp"), Theme.HotGradient, 110, delegate { pad.Load(Heart()); }));
        buttons.Controls.Add(Button(Lang.T("Temizle"), Theme.NeutralGradient, 110, delegate { pad.Clear(); }));
        Controls.Add(pad);
        Controls.Add(buttons);
        Controls.Add(info);
        DarkStyle.Apply(this);
    }

    /// <summary>Çizilen çizgiler (taban çerçevesinde, m).</summary>
    public List<double[]> Strokes() { return pad.Strokes(); }

    private static PillButton Button(string text, Color[] colors, int width, EventHandler click)
    {
        PillButton b = new PillButton();
        b.Configure(text, colors, width);
        b.Click += click;
        return b;
    }

    // Örnek kalp eğrisi (tek çizgi): x(t) = 16 sin³t, y(t) = 13 cos t − 5 cos 2t − 2 cos 3t − cos 4t, kâğıda ölçeklenir.
    private static List<double[]> Heart()
    {
        double[] s = new double[2 * 121];
        for (int k = 0; k <= 120; k++)
        {
            double t = 2 * Math.PI * k / 120;
            double hx = 16 * Math.Pow(Math.Sin(t), 3), hy = 13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t);
            s[2 * k] = 0.158 - hy * 0.0022;   // kalbin üstü tabana yakın (kola karşıdan bakan için yukarı)
            s[2 * k + 1] = hx * 0.0022;
        }
        List<double[]> list = new List<double[]>();
        list.Add(s);
        return list;
    }
}
