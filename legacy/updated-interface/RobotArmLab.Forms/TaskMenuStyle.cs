using System.Drawing;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Hızlı çubuktaki kategori menülerinin çizimi: tema zemini, ince kenar, seçili satırda açılan zemin ve hazır siyah
/// işaret yerine kategorinin camgöbeği vurgusuyla çizilen ✓ (koyu zeminde siyah işaret görünmez).
/// </summary>
public sealed class TaskMenuRenderer : ToolStripProfessionalRenderer
{
    /// <summary>Tema renklerini kullanan renk tablosuyla kurar.</summary>
    public TaskMenuRenderer() : base(new TaskMenuColors())
    {
        RoundedEdges = false;
    }

    /// <summary>Seçili görevin işaretini vurgu rengiyle çizer.</summary>
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        TextRenderer.DrawText(e.Graphics, "✓", Theme.BodyBold, e.ImageRectangle, Theme.AccentB,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    /// <summary>Satır yazılarını temanın yazı rengiyle çizer (başlık satırı kendi soluk rengini korur).</summary>
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (!(e.Item is ToolStripLabel))
            e.TextColor = Theme.Ink;
        base.OnRenderItemText(e);
    }
}

/// <summary>Kategori menülerinin renk tablosu; renkler her çizimde Theme'den okunur.</summary>
public sealed class TaskMenuColors : ProfessionalColorTable
{
    /// <summary>Menü zemini.</summary>
    public override Color ToolStripDropDownBackground { get { return Theme.Panel2; } }

    /// <summary>Sol işaret sütununun zemini (başı).</summary>
    public override Color ImageMarginGradientBegin { get { return Theme.Panel2; } }

    /// <summary>Sol işaret sütununun zemini (ortası).</summary>
    public override Color ImageMarginGradientMiddle { get { return Theme.Panel2; } }

    /// <summary>Sol işaret sütununun zemini (sonu).</summary>
    public override Color ImageMarginGradientEnd { get { return Theme.Panel2; } }

    /// <summary>Menünün dış kenarı.</summary>
    public override Color MenuBorder { get { return Theme.Line; } }

    /// <summary>Fare üstündeki satırın kenarı.</summary>
    public override Color MenuItemBorder { get { return Theme.AccentA; } }

    /// <summary>Fare üstündeki satırın zemini.</summary>
    public override Color MenuItemSelected { get { return Theme.Lighten(Theme.Panel2, 0.12f); } }

    /// <summary>Ayırıcı çizginin koyu yüzü.</summary>
    public override Color SeparatorDark { get { return Theme.Line; } }

    /// <summary>Ayırıcı çizginin açık yüzü.</summary>
    public override Color SeparatorLight { get { return Theme.Panel2; } }

    /// <summary>İşaretli satırın işaret zemini (✓ kendi rengiyle çizilir).</summary>
    public override Color CheckBackground { get { return Theme.Panel2; } }

    /// <summary>Fare üstündeki işaretli satırın işaret zemini.</summary>
    public override Color CheckSelectedBackground { get { return Theme.Lighten(Theme.Panel2, 0.12f); } }

    /// <summary>Basılı işaretli satırın işaret zemini.</summary>
    public override Color CheckPressedBackground { get { return Theme.Lighten(Theme.Panel2, 0.12f); } }
}
