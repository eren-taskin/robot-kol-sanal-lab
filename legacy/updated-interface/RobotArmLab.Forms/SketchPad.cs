using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Forms;

/// <summary>
/// Çizim tahtası: kolun çizebildiği kâğıt bölgesinin ölçekli resmi. Fareyle basılı tutup sürükleyince çizgi çizilir.
/// Noktalar doğrudan taban çerçevesinde metre olarak saklanır: yatay eksen y (sol −9 cm, sağ +9 cm), düşey eksen x
/// (üst 12 cm, alt 20 cm), yani kola karşıdan bakan biri gibi; kâğıttaki yazı da bu yönde okunur.
/// </summary>
public class SketchPad : Control
{
    private readonly List<List<PointF>> strokes = new List<List<PointF>>();   // metre: X = taban y, Y = taban x
    private List<PointF> current;

    /// <summary>Titremesiz çizim, artı biçimli imleç.</summary>
    public SketchPad()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Cross;
        BackColor = Theme.Background;
    }

    /// <summary>Çizgiler, taban çerçevesinde [x0, y0, x1, y1, ...] (m).</summary>
    public List<double[]> Strokes()
    {
        List<double[]> list = new List<double[]>();
        for (int k = 0; k < strokes.Count; k++)
        {
            double[] s = new double[2 * strokes[k].Count];
            for (int j = 0; j < strokes[k].Count; j++)
            {
                s[2 * j] = strokes[k][j].Y;
                s[2 * j + 1] = strokes[k][j].X;
            }
            list.Add(s);
        }
        return list;
    }

    /// <summary>Var olan çizgileri yükler (taban çerçevesinde, m).</summary>
    public void Load(List<double[]> list)
    {
        strokes.Clear();
        for (int k = 0; list != null && k < list.Count; k++)
        {
            List<PointF> s = new List<PointF>();
            for (int j = 0; j + 1 < list[k].Length; j += 2)
                s.Add(new PointF((float)list[k][j + 1], (float)list[k][j]));
            strokes.Add(s);
        }
        Invalidate();
    }

    /// <summary>Bütün çizgileri siler.</summary>
    public void Clear()
    {
        strokes.Clear();
        Invalidate();
    }

    /// <summary>Basınca yeni çizgi başlar.</summary>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        current = new List<PointF>();
        current.Add(ToMeters(e.Location));
        strokes.Add(current);
        base.OnMouseDown(e);
    }

    /// <summary>Basılı sürüklerken çizgiye nokta eklenir.</summary>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (current != null && e.Button == MouseButtons.Left)
        {
            current.Add(ToMeters(e.Location));
            Invalidate();
        }
        base.OnMouseMove(e);
    }

    /// <summary>Bırakınca çizgi biter.</summary>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        current = null;
        base.OnMouseUp(e);
    }

    /// <summary>Kâğıdı, 1 cm'lik noktalı ızgarayı ve çizgileri çizer.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        RectangleF paper = Paper();
        using (GraphicsPath p = Theme.Rounded(paper, 10f))
        using (SolidBrush white = new SolidBrush(Color.White))
        using (Pen edge = new Pen(Theme.AccentB, 2f))
        {
            g.FillPath(white, p);
            g.DrawPath(edge, p);
        }
        using (SolidBrush dot = new SolidBrush(Color.FromArgb(0xcb, 0xd5, 0xe1)))
        {
            for (double y = -FreehandSketch.HalfY; y <= FreehandSketch.HalfY + 1e-9; y += 0.01)
                for (double x = FreehandSketch.MinX; x <= FreehandSketch.MaxX + 1e-9; x += 0.01)
                {
                    PointF c = ToScreen(new PointF((float)y, (float)x));
                    g.FillEllipse(dot, c.X - 1.5f, c.Y - 1.5f, 3f, 3f);
                }
        }
        using (Pen ink = new Pen(Theme.ToDrawing(Theme.InkLine), 3.5f))
        {
            ink.StartCap = ink.EndCap = LineCap.Round;
            ink.LineJoin = LineJoin.Round;
            for (int k = 0; k < strokes.Count; k++)
                for (int j = 1; j < strokes[k].Count; j++)
                    g.DrawLine(ink, ToScreen(strokes[k][j - 1]), ToScreen(strokes[k][j]));
        }
    }

    // Kâğıdın ekrandaki dikdörtgeni: en-boy oranı bölgeninkiyle aynı, kenarlarda 16 piksel boşluk.
    private RectangleF Paper()
    {
        double w = 2 * FreehandSketch.HalfY, h = FreehandSketch.MaxX - FreehandSketch.MinX;
        float scale = (float)Math.Min((Width - 32) / w, (Height - 32) / h);
        float pw = (float)(w * scale), ph = (float)(h * scale);
        return new RectangleF((Width - pw) / 2f, (Height - ph) / 2f, pw, ph);
    }

    private PointF ToScreen(PointF m)
    {
        RectangleF p = Paper();
        float sx = (float)((m.X + FreehandSketch.HalfY) / (2 * FreehandSketch.HalfY));
        float sy = (float)((m.Y - FreehandSketch.MinX) / (FreehandSketch.MaxX - FreehandSketch.MinX));
        return new PointF(p.X + sx * p.Width, p.Y + sy * p.Height);
    }

    private PointF ToMeters(Point s)
    {
        RectangleF p = Paper();
        double y = -FreehandSketch.HalfY + (s.X - p.X) / p.Width * 2 * FreehandSketch.HalfY;
        double x = FreehandSketch.MinX + (s.Y - p.Y) / p.Height * (FreehandSketch.MaxX - FreehandSketch.MinX);
        return new PointF((float)y, (float)x);
    }
}
