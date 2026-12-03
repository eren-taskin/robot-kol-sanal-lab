using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// Görev seçicideki tek görev kartı: yuvarlak köşeli, üstte kısa ad, altında bir satırlık açıklama. Seçiliyse solda
/// kategorinin renk şeridi, renkli kenar ve sağda ✓ görünür; fare üstüne gelince zemin açılır. Metinler çizim anında
/// çevrilir (<see cref="Lang.T"/>), böylece dil ne olursa olsun doğru görünür.
/// </summary>
public class TaskCard : Control
{
    /// <summary>Kartın yüksekliği, piksel.</summary>
    public const int CardHeight = 44;

    private static readonly Font SummaryFont = new Font("Segoe UI", 8.5f);
    private bool hover, selected;

    /// <summary>Kartın gösterdiği görev.</summary>
    public TaskKind Task { get; private set; }

    /// <summary>Kategorinin renk geçişi (seçili şerit ve kenar).</summary>
    public Color[] Accent { get; private set; } = Theme.MainGradient;

    /// <summary>Seçili mi; değişince yeniden çizer.</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Selected
    {
        get { return selected; }
        set { if (selected != value) { selected = value; Invalidate(); } }
    }

    /// <summary>Titremesiz çizim, el imleci.</summary>
    public TaskCard()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
        Height = CardHeight;
    }

    /// <summary>Kartı bir göreve ve kategorinin rengine bağlar.</summary>
    public void Bind(TaskKind task, Color[] accent)
    {
        Task = task;
        Accent = accent;
        AccessibleName = Lang.T(ScenarioTexts.Title(task));
        Invalidate();
    }

    /// <summary>Kartı çizer: zemin, kenar, seçiliyse renk şeridi ve ✓, sonra ad ve açıklama.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : Theme.Panel);
        RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Color fill = selected ? Theme.Lighten(Theme.Panel2, 0.06f) : hover ? Theme.Lighten(Theme.Panel2, 0.03f) : Theme.Panel2;
        using (GraphicsPath path = Theme.Rounded(r, 8f))
        using (SolidBrush b = new SolidBrush(fill))
        using (Pen border = new Pen(selected ? Accent[0] : Focused ? Theme.Muted : Theme.Line, selected ? 1.6f : 1f))
        {
            g.FillPath(b, path);
            g.DrawPath(border, path);
        }
        int right = Width - 10;
        if (selected)
        {
            RectangleF bar = new RectangleF(6f, 8f, 4f, Height - 16f);
            using (LinearGradientBrush gb = Theme.Gradient(bar, Accent[0], Accent[1], 90f))
                g.FillRectangle(gb, bar);
            TextRenderer.DrawText(g, "✓", Theme.BodyBold, new Rectangle(Width - 28, 0, 20, Height), Accent[1],
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            right = Width - 30;
        }
        Rectangle title = new Rectangle(16, 4, right - 16, 20);
        Rectangle summary = new Rectangle(16, 23, right - 16, 18);
        TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(g, Lang.T(ScenarioTexts.Title(Task)), Theme.BodyBold, title, Theme.Ink, flags);
        TextRenderer.DrawText(g, Lang.T(ScenarioTexts.Summary(Task)), SummaryFont, summary, Theme.Muted, flags);
    }

    /// <summary>Boşluk ve Enter tıklama sayılır (klavyeyle seçim).</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            OnClick(EventArgs.Empty);
        }
        base.OnKeyDown(e);
    }

    /// <summary>Fare girince zemin açılır.</summary>
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }

    /// <summary>Fare çıkınca zemin eski hâline döner.</summary>
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

    /// <summary>Odak gelince kenar belirginleşir.</summary>
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }

    /// <summary>Odak gidince kenar eski hâline döner.</summary>
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
}
