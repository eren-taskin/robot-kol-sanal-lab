using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Hazır WinForms denetimlerini (sayı kutuları, açılır listeler, onay kutuları, özellik tablosu, veri tablosu ...)
/// seçili temanın (koyu veya açık) renklerine boyar. Denetim ağacında özyinelemeli gezer; kendi çizimini yapan denetimlere (kartlar, düğmeler,
/// grafikler) dokunmaz. Koyu temada pencerenin Windows başlık çubuğunu da koyu yapar.
/// </summary>
public static class DarkStyle
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>Pencereyi ve bütün alt denetimlerini koyu temaya çevirir.</summary>
    public static void Apply(Form form)
    {
        form.BackColor = Theme.Background;
        form.ForeColor = Theme.Ink;
        form.Font = Theme.Body;
        Walk(form);
        form.HandleCreated += delegate { DarkTitleBar(form); };
        if (form.IsHandleCreated)
            DarkTitleBar(form);
    }

    /// <summary>Verilen denetimi ve altındakileri koyu temaya çevirir (sonradan eklenen paneller için).</summary>
    public static void Walk(Control root)
    {
        Style(root);
        for (int k = 0; k < root.Controls.Count; k++)
            Walk(root.Controls[k]);
    }

    // Windows 10 (20H1) ve 11'de başlık çubuğunu koyu yapar (DWMWA_USE_IMMERSIVE_DARK_MODE = 20); eski sürümlerde etkisizdir.
    private static void DarkTitleBar(Form form)
    {
        int on = Theme.Dark ? 1 : 0;
        try { DwmSetWindowAttribute(form.Handle, 20, ref on, sizeof(int)); }
        catch (DllNotFoundException) { }
    }

    private static void Style(Control c)
    {
        if (c is PropertyGrid)
            StyleGrid((PropertyGrid)c);
        else if (c is DataGridView)
            StyleTable((DataGridView)c);
        else if (c is NumericUpDown || c is TextBox || c is ListBox || c is RichTextBox)
            Input(c);
        else if (c is ComboBox)
        {
            ((ComboBox)c).FlatStyle = FlatStyle.Flat;
            Input(c);
            ComboBoxPainter.Attach((ComboBox)c);   // beyaz kenarlık ve ok düğmesi yerine tema renkleri
        }
        else if (c is CheckBox || c is RadioButton || c is GroupBox)
            c.ForeColor = Theme.Ink;
        else if (c is Button)
            StyleButton((Button)c);
        else if (c is Label)
            c.ForeColor = c.ForeColor == Color.DarkRed ? Theme.Crit : c.ForeColor == SystemColors.ControlText ? Theme.Ink : c.ForeColor;
        else if (c is UserControl || c is Panel || c is SplitContainer || c is SplitterPanel)
        {
            if (!(c is Card) && !(c is GradientHeader))
                c.BackColor = c.Parent is Card || c.Parent is PageSwitcher || c is PageSwitcher ? Theme.Panel : c.BackColor;
        }
    }

    private static void Input(Control c)
    {
        c.BackColor = Theme.Panel2;
        c.ForeColor = Theme.Ink;
        if (c is NumericUpDown)
            ((NumericUpDown)c).BorderStyle = BorderStyle.FixedSingle;
        if (c is TextBox)
            ((TextBox)c).BorderStyle = BorderStyle.FixedSingle;
    }

    private static void StyleButton(Button b)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Theme.Line;
        b.BackColor = Theme.Panel2;
        b.ForeColor = Theme.Ink;
        b.Font = Theme.BodyBold;
        b.Cursor = Cursors.Hand;
    }

    private static void StyleGrid(PropertyGrid g)
    {
        g.BackColor = Theme.Panel;
        g.ViewBackColor = Theme.Panel2;
        g.ViewForeColor = Theme.Ink;
        g.LineColor = Theme.Panel;
        g.CategoryForeColor = Theme.Accent;
        g.CategorySplitterColor = Theme.Line;
        g.ViewBorderColor = Theme.Line;
        g.HelpBackColor = Theme.Panel;
        g.HelpForeColor = Theme.Muted;
        g.HelpBorderColor = Theme.Line;
        g.CommandsBackColor = Theme.Panel;
        g.DisabledItemForeColor = Theme.Muted;
        g.SelectedItemWithFocusBackColor = Theme.AccentA;
        g.SelectedItemWithFocusForeColor = Color.White;
    }

    private static void StyleTable(DataGridView t)
    {
        t.EnableHeadersVisualStyles = false;
        t.BackgroundColor = Theme.Panel;
        t.GridColor = Theme.Line;
        t.BorderStyle = BorderStyle.None;
        t.DefaultCellStyle.BackColor = Theme.Panel2;
        t.DefaultCellStyle.ForeColor = Theme.Ink;
        t.DefaultCellStyle.SelectionBackColor = Theme.AccentA;
        t.DefaultCellStyle.SelectionForeColor = Color.White;
        t.ColumnHeadersDefaultCellStyle.BackColor = Theme.Panel;
        t.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Accent;
        t.ColumnHeadersDefaultCellStyle.Font = Theme.BodyBold;
        t.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
    }
}
