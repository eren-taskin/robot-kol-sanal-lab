using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Düz (Flat) açılır listede Windows kenarlığı ve ok düğmesini sistem renkleriyle (beyaz / açık gri) çizer; koyu temada
/// bu, koyu kutunun çevresinde beyaz bir çerçeve bırakır. Bu sınıf liste kutusunun pencere iletilerini dinler ve her
/// boyamadan sonra kenarlığı, ok düğmesini ve oku temanın renkleriyle yeniden çizer. Yalnız görünüşü değiştirir.
/// </summary>
public sealed class ComboBoxPainter : NativeWindow
{
    private const int WmPaint = 0x000F;
    private static readonly List<ComboBox> Attached = new List<ComboBox>();
    private readonly ComboBox box;

    private ComboBoxPainter(ComboBox box)
    {
        this.box = box;
        if (box.IsHandleCreated)
            AssignHandle(box.Handle);
        box.HandleCreated += delegate { AssignHandle(box.Handle); };
        box.HandleDestroyed += delegate { ReleaseHandle(); };
        box.Disposed += delegate { Attached.Remove(box); };
    }

    /// <summary>Liste kutusuna boyacıyı bir kez bağlar (ikinci çağrı etkisizdir).</summary>
    public static void Attach(ComboBox box)
    {
        for (int k = 0; k < Attached.Count; k++)
            if (Attached[k] == box)
                return;
        Attached.Add(box);
        new ComboBoxPainter(box);
    }

    /// <summary>Önce Windows boyar, ardından kenarlık ve ok düğmesi temanın renkleriyle üstüne çizilir.</summary>
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WmPaint && box.FlatStyle == FlatStyle.Flat)
            PaintFrame();
    }

    private void PaintFrame()
    {
        Rectangle r = box.ClientRectangle;
        if (r.Width < 4 || r.Height < 4)
            return;
        int w = SystemInformation.VerticalScrollBarWidth;   // ok düğmesinin genişliği
        Rectangle button = new Rectangle(r.Right - w - 2, r.Top + 1, w + 1, r.Height - 2);
        int cx = button.Left + button.Width / 2;
        int cy = r.Top + r.Height / 2;
        Point[] arrow = { new Point(cx - 4, cy - 2), new Point(cx + 4, cy - 2), new Point(cx, cy + 2) };
        using (Graphics g = Graphics.FromHwnd(box.Handle))
        using (SolidBrush back = new SolidBrush(box.BackColor))
        using (SolidBrush ink = new SolidBrush(box.Enabled ? Theme.Ink : Theme.Muted))
        using (Pen line = new Pen(Theme.Line))
        {
            g.FillRectangle(back, button);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillPolygon(ink, arrow);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
            g.DrawRectangle(line, 0, 0, r.Width - 1, r.Height - 1);
        }
    }
}
