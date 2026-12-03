using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Sekme denetiminin yerine geçen sayfa değiştirici: üstte hap biçimli düğmeler (seçili olan renk geçişli), altta
/// seçili sayfanın içeriği. Düğmeler gerekirse birkaç satıra sarılır ve satırların yeri hiç değişmez.
/// </summary>
public class PageSwitcher : UserControl
{
    private const int PillHeight = 30, Gap = 6;

    private readonly List<string> titles = new List<string>();
    private readonly List<Control> pages = new List<Control>();
    private readonly List<RectangleF> pills = new List<RectangleF>();
    private readonly Panel strip = new Panel();
    private readonly Panel host = new Panel();
    private int selected = -1, hover = -1;

    /// <summary>Seçili sayfa değişince tetiklenir.</summary>
    public event EventHandler SelectedChanged;

    /// <summary>Düğme şeridini ve içerik alanını kurar.</summary>
    public PageSwitcher()
    {
        BackColor = Theme.Panel;
        host.Dock = DockStyle.Fill;
        host.BackColor = Theme.Panel;
        host.Padding = new Padding(0, 6, 0, 0);
        strip.Dock = DockStyle.Top;
        strip.Height = PillHeight + 4;
        strip.BackColor = Theme.Panel;
        strip.Paint += PaintStrip;
        strip.MouseMove += delegate (object s, MouseEventArgs e) { SetHover(HitTest(e.Location)); };
        strip.MouseLeave += delegate { SetHover(-1); };
        strip.MouseClick += delegate (object s, MouseEventArgs e) { int k = HitTest(e.Location); if (k >= 0) SelectedIndex = k; };
        strip.Resize += delegate { Layout_(); };
        strip.Cursor = Cursors.Hand;
        Controls.Add(host);
        Controls.Add(strip);
    }

    /// <summary>Bir sayfa ekler; ilk eklenen sayfa seçili olur.</summary>
    public void AddPage(string title, Control content)
    {
        content.Dock = DockStyle.Fill;
        content.Visible = false;
        titles.Add(Lang.T(title));
        pages.Add(content);
        host.Controls.Add(content);
        Layout_();
        if (selected < 0)
            SelectedIndex = 0;
    }

    /// <summary>Seçili sayfanın sırası.</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get { return selected; }
        set
        {
            if (value < 0 || value >= pages.Count || value == selected)
                return;
            if (selected >= 0)
                pages[selected].Visible = false;
            selected = value;
            pages[selected].Visible = true;
            strip.Invalidate();
            if (SelectedChanged != null)
                SelectedChanged(this, EventArgs.Empty);
        }
    }

    /// <summary>Seçili sayfanın içeriği (sayfa yoksa null).</summary>
    public Control SelectedPage { get { return selected >= 0 ? pages[selected] : null; } }

    /// <summary>Verilen içeriği taşıyan sayfayı seçer.</summary>
    public void Select(Control content)
    {
        SelectedIndex = pages.IndexOf(content);
    }

    /// <summary>Verilen içeriği sayfalardan çıkarır (ör. 3B açılamazsa 2B görünüm başka yere taşınır).</summary>
    public void RemovePage(Control content)
    {
        int k = pages.IndexOf(content);
        if (k < 0)
            return;
        host.Controls.Remove(content);
        pages.RemoveAt(k);
        titles.RemoveAt(k);
        selected = -1;
        Layout_();
        SelectedIndex = 0;
    }

    // Düğmeleri yazı genişliğine göre soldan sağa dizer, sığmazsa alt satıra geçer; şerit yüksekliği satır sayısına uyar.
    private void Layout_()
    {
        pills.Clear();
        float x = 0f, y = 2f;
        for (int k = 0; k < titles.Count; k++)
        {
            float w = TextRenderer.MeasureText(titles[k], Theme.BodyBold).Width + 28f;
            if (x > 0f && x + w > strip.ClientSize.Width)
            {
                x = 0f;
                y += PillHeight + Gap;
            }
            pills.Add(new RectangleF(x, y, w, PillHeight));
            x += w + Gap;
        }
        int height = (int)(y + PillHeight + 4f);
        if (strip.Height != height)
            strip.Height = height;
        strip.Invalidate();
    }

    private void PaintStrip(object sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int k = 0; k < pills.Count; k++)
        {
            RectangleF r = pills[k];
            using (GraphicsPath path = Theme.Rounded(r, r.Height / 2f))
            {
                if (k == selected)
                {
                    using (LinearGradientBrush b = Theme.Gradient(r, Theme.AccentA, Theme.AccentB, 0f))
                        g.FillPath(b, path);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(k == hover ? Theme.Line : Theme.Panel2))
                        g.FillPath(b, path);
                }
            }
            Color text = k == selected ? Color.White : Theme.Ink;
            TextRenderer.DrawText(g, titles[k], Theme.BodyBold, Rectangle.Round(r), text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private int HitTest(Point p)
    {
        for (int k = 0; k < pills.Count; k++)
        {
            if (pills[k].Contains(p))
                return k;
        }
        return -1;
    }

    private void SetHover(int k)
    {
        if (k == hover)
            return;
        hover = k;
        strip.Invalidate();
    }
}
