using System.Drawing;
using System.Windows.Forms;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Forms;

/// <summary>
/// Hızlı çubuğun kategori menüleri: Görev sekmesindeki seçiciyle aynı dört kategori (<see cref="TaskCategories"/>)
/// birer açılır menü düğmesidir. Menüden bir görev seçmek onu tek tıkla kurar ve başlatır (<c>RunQuickTask</c>);
/// o an seçili görevin yanında ✓ görünür. Yol ve çizim menüsünde ayrıca "Yıldız çiz" ve "Serbest çizim…" kısayolları vardır.
/// </summary>
public partial class MainForm
{
    private const int MenuButtonPadding = 24;   // menü düğmesinde yazının iki yanındaki toplam boşluk, piksel

    // Her kategori için bir menü düğmesi ekler (Yaz düğmesinden sonra, durum yazısından önce).
    private void AddTaskMenus()
    {
        for (int c = 0; c < TaskCategories.Count; c++)
        {
            ContextMenuStrip menu = BuildTaskMenu(c);
            string text = TaskCategories.Icon(c) + "  " + Lang.T(TaskCategories.ShortName(c)) + "  ▾";
            int width = TextRenderer.MeasureText(text, Theme.BodyBold).Width + MenuButtonPadding;
            PillButton button = null;
            button = AddQuickButton(text, TaskCategories.Accent(c), width,
                delegate { menu.Show(button, new Point(0, button.Height)); });
            button.AccessibleName = Lang.T(TaskCategories.Name(c));
        }
    }

    // Kategorinin menüsünü kurar: soluk başlık, ayırıcı, görevler (ipucu bir satırlık açıklama).
    private ContextMenuStrip BuildTaskMenu(int category)
    {
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Renderer = new TaskMenuRenderer();
        menu.Font = Theme.Body;
        menu.ShowItemToolTips = true;
        ToolStripLabel head = new ToolStripLabel(Lang.T(TaskCategories.Name(category)));
        head.Font = Theme.BodyBold;
        head.ForeColor = Theme.Muted;
        menu.Items.Add(head);
        menu.Items.Add(new ToolStripSeparator());
        foreach (TaskKind task in TaskCategories.Tasks(category))
        {
            TaskKind t = task;
            ToolStripMenuItem item = new ToolStripMenuItem(Lang.T(ScenarioTexts.Title(t)));
            item.ToolTipText = Lang.T(ScenarioTexts.Summary(t));
            item.Tag = t;
            item.Click += delegate { RunQuickTask(t, session.Closed.DrawingShape, session.Closed.DrawingText); };
            menu.Items.Add(item);
        }
        if (category == TaskCategories.Of(TaskKind.Drawing))
            AddDrawingShortcuts(menu);
        menu.Opening += delegate { MarkCurrentTask(menu); };
        FormClosed += delegate { menu.Dispose(); };   // pencere dil/tema değişince yeniden kurulur
        return menu;
    }

    // Yol ve çizim menüsünün kısayolları: yıldız çizimi ve çizim tahtası.
    private void AddDrawingShortcuts(ContextMenuStrip menu)
    {
        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem star = new ToolStripMenuItem("★  " + Lang.T("Yıldız çiz"));
        star.Click += delegate { RunQuickTask(TaskKind.Drawing, DrawingShape.Star, session.Closed.DrawingText); };
        ToolStripMenuItem sketch = new ToolStripMenuItem("✏  " + Lang.T("Serbest çizim…"));
        sketch.ToolTipText = Lang.T("Çizim tahtasını açar; kol çizdiğinizi kâğıda aynen çizer.");
        sketch.Click += delegate { OpenSketch(); };
        menu.Items.Add(star);
        menu.Items.Add(sketch);
    }

    // Menü açılırken kapalı çevrimde koşan görevin yanına ✓ koyar.
    private void MarkCurrentTask(ContextMenuStrip menu)
    {
        foreach (ToolStripItem i in menu.Items)
        {
            ToolStripMenuItem item = i as ToolStripMenuItem;
            if (item != null && item.Tag is TaskKind)
                item.Checked = session.ClosedLoop && session.Closed.Task == (TaskKind)item.Tag;
        }
    }
}
