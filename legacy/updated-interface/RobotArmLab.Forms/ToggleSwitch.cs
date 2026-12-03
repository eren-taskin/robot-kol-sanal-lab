using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Açma-kapama anahtarı: solda kayan düğmeli hap, sağında yazı. Açıkken hap renk geçişlidir. Tıklayınca
/// <see cref="Checked"/> değişir ve <see cref="CheckedChanged"/> olayı tetiklenir (CheckBox gibi kullanılır).
/// </summary>
public class ToggleSwitch : Control
{
    private bool isChecked;

    /// <summary>Anahtarın durumu değişince tetiklenir.</summary>
    public event EventHandler CheckedChanged;

    /// <summary>Titremesiz çizim.</summary>
    public ToggleSwitch()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        ForeColor = Color.White;
        Font = Theme.BodyBold;
        Cursor = Cursors.Hand;
        Size = new Size(260, 30);
    }

    /// <summary>Anahtar açık mı.</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get { return isChecked; }
        set
        {
            if (isChecked == value)
                return;
            isChecked = value;
            Invalidate();
            if (CheckedChanged != null)
                CheckedChanged(this, EventArgs.Empty);
        }
    }

    /// <summary>Tıklayınca durumu değiştirir.</summary>
    protected override void OnClick(EventArgs e)
    {
        Checked = !Checked;
        base.OnClick(e);
    }

    /// <summary>Hapı, düğmeyi ve yazıyı çizer.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float h = Math.Min(22f, Height - 4f), w = 2f * h;
        RectangleF track = new RectangleF(2f, (Height - h) / 2f, w, h);
        using (GraphicsPath path = Theme.Rounded(track, h / 2f))
        {
            if (isChecked)
            {
                using (LinearGradientBrush b = Theme.Gradient(track, Theme.GoGradient[0], Theme.GoGradient[1], 0f))
                    g.FillPath(b, path);
            }
            else
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(0x47, 0x55, 0x69)))
                    g.FillPath(b, path);
            }
        }
        float knob = h - 6f, x = isChecked ? track.Right - knob - 3f : track.X + 3f;
        using (SolidBrush white = new SolidBrush(Color.White))
            g.FillEllipse(white, x, track.Y + 3f, knob, knob);
        Rectangle text = new Rectangle((int)(track.Right + 8f), 0, Width - (int)track.Right - 8, Height);
        TextRenderer.DrawText(g, Text, Font, text, ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}
