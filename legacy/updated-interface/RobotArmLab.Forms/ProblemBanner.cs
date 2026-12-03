using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Görev yapılamadığında 3B sahnenin üstünde çıkan kırmızı şerit: "Kol bunu yapamaz" başlığı, altında Core'un verdiği
/// neden (ör. "blok tabandan 316 mm uzakta, kol en çok 186 mm'ye erişir") ve kapatma düğmesi. Koşu başarıyla
/// kurulunca kendiliğinden kapanır. Şerit yalnız gösterir; nedeni Core hesaplar.
/// </summary>
public class ProblemBanner : Panel
{
    private readonly Label title = new Label();
    private readonly Label reason = new Label();

    /// <summary>Şeridi kurar; başta gizlidir.</summary>
    public ProblemBanner()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw, true);
        Height = 84;
        Padding = new Padding(14, 8, 10, 8);
        PillButton close = new PillButton();
        close.Configure("✕  " + Lang.T("Kapat"), Theme.NeutralGradient, 96);
        close.Dock = DockStyle.Right;
        close.Click += delegate { Visible = false; };
        title.Dock = DockStyle.Top;
        title.Height = 26;
        title.Font = Theme.Title;
        title.ForeColor = Color.White;
        title.BackColor = Color.Transparent;
        title.Text = "⚠  " + Lang.T("Kol bunu yapamaz");
        reason.Dock = DockStyle.Fill;
        reason.Font = Theme.Body;
        reason.ForeColor = Color.FromArgb(245, 255, 240, 240);
        reason.BackColor = Color.Transparent;
        Controls.Add(reason);
        Controls.Add(title);
        Controls.Add(close);
        Visible = false;
    }

    /// <summary>Nedeni (çevrilmiş olarak) gösterir; birden çok neden satır satır yazılır.</summary>
    public void ShowProblem(string text)
    {
        reason.Text = text;
        Visible = true;
        BringToFront();
    }

    /// <summary>Kırmızıdan turuncuya renk geçişli zemini çizer.</summary>
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        Rectangle r = ClientRectangle;
        using (LinearGradientBrush b = Theme.Gradient(r, Color.FromArgb(0xb9, 0x1c, 0x1c), Color.FromArgb(0xea, 0x58, 0x0c), 0f))
            e.Graphics.FillRectangle(b, r);
    }
}
