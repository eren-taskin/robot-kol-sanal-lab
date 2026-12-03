using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Sunum modunun şeridi: renk geçişli zeminde "Sunum 3/10 · başlık", altında adımın açıklaması, sağda önceki / sonraki /
/// bitir düğmeleri. Düğmeler olay olarak MainForm'a bildirilir; şerit yalnız gösterir.
/// </summary>
public class PresentationBanner : Panel
{
    private readonly Label title = new Label();
    private readonly Label caption = new Label();

    /// <summary>Önceki adım istendi.</summary>
    public event EventHandler PreviousClicked;

    /// <summary>Sonraki adım istendi.</summary>
    public event EventHandler NextClicked;

    /// <summary>Sunum bitirildi.</summary>
    public event EventHandler StopClicked;

    /// <summary>Şeridi kurar; başta gizlidir.</summary>
    public PresentationBanner()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw, true);
        Height = 88;
        Padding = new Padding(14, 8, 10, 8);
        FlowLayoutPanel buttons = new FlowLayoutPanel();
        buttons.Dock = DockStyle.Right;
        buttons.Width = 330;
        buttons.BackColor = Color.Transparent;
        buttons.Padding = new Padding(0, 18, 0, 0);
        buttons.Controls.Add(Button("◀  " + Lang.T("Önceki"), 100, delegate { Raise(PreviousClicked); }));
        buttons.Controls.Add(Button(Lang.T("Sonraki") + "  ▶", 110, delegate { Raise(NextClicked); }));
        buttons.Controls.Add(Button("■  " + Lang.T("Bitir"), 90, delegate { Raise(StopClicked); }));
        title.Dock = DockStyle.Top;
        title.Height = 28;
        title.Font = Theme.Title;
        title.ForeColor = Color.White;
        title.BackColor = Color.Transparent;
        caption.Dock = DockStyle.Fill;
        caption.Font = Theme.Body;
        caption.ForeColor = Color.FromArgb(235, 240, 248, 255);
        caption.BackColor = Color.Transparent;
        Controls.Add(caption);
        Controls.Add(title);
        Controls.Add(buttons);
        Visible = false;
    }

    /// <summary>Adımı gösterir: sırası (0'dan), adım sayısı, başlık ve açıklama (çevrilmiş olarak verilir).</summary>
    public void ShowStep(int index, int count, string stepTitle, string stepCaption)
    {
        title.Text = "🎬  " + Lang.T("Sunum") + " " + (index + 1) + "/" + count + "  ·  " + stepTitle;
        caption.Text = stepCaption;
        Visible = true;
    }

    /// <summary>Renk geçişli zemini çizer.</summary>
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        Rectangle r = ClientRectangle;
        using (LinearGradientBrush b = Theme.Gradient(r, Theme.Header[0], Theme.Header[1], 0f))
            e.Graphics.FillRectangle(b, r);
    }

    private static PillButton Button(string text, int width, EventHandler click)
    {
        PillButton b = new PillButton();
        b.Configure(text, Theme.NeutralGradient, width);
        b.Click += click;
        return b;
    }

    private void Raise(EventHandler handler)
    {
        if (handler != null)
            handler(this, EventArgs.Empty);
    }
}
