using System;
using System.Drawing;
using System.Windows.Forms;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// Görev sekmesinin üstündeki kategorili görev seçici. Üstte dört kategori hapı vardır; altında kategori başlığı
/// (solda tam ad, sağda seçili görevin adı) ve o kategorinin görev kartları (<see cref="TaskCard"/>) durur.
/// Hapa basmak yalnız gösterilen kategoriyi değiştirir; görev bir karta basınca seçilir ve <see cref="SelectedChanged"/>
/// olayı çalışır. Yükseklik gösterilen kart sayısına uyar; Görev sekmesi alttaki ayarları buna göre kaydırır.
/// </summary>
public class TaskPicker : UserControl
{
    /// <summary>Seçicinin genişliği, piksel (Görev sekmesinin dar düzenine sığar).</summary>
    public const int PickerWidth = 336;

    private const int ChipHeight = 30, ChipGap = 4, HeaderTop = 38, CardsTop = 62, CardGap = 6;
    private readonly PillButton[] chips = new PillButton[TaskCategories.Count];
    private readonly TaskCard[] cards = new TaskCard[TaskCategories.MaxTasks];
    private TaskKind selected = TaskKind.JointStep;
    private int shownCategory;

    /// <summary>Kullanıcı ya da kod başka bir görev seçince çalışır (aynı görev yeniden seçilirse çalışmaz).</summary>
    public event EventHandler SelectedChanged;

    /// <summary>Seçilen görev. Atanınca görevin kategorisi gösterilir.</summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public TaskKind Selected
    {
        get { return selected; }
        set
        {
            bool changed = selected != value;
            selected = value;
            ShowCategory(TaskCategories.Of(value));
            if (changed && SelectedChanged != null)
                SelectedChanged(this, EventArgs.Empty);
        }
    }

    /// <summary>Hapları ve kartları kurar; ilk kategoriyi gösterir.</summary>
    public TaskPicker()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Width = PickerWidth;
        AddChips();
        for (int k = 0; k < cards.Length; k++)
        {
            TaskCard card = new TaskCard();
            card.Bounds = new Rectangle(0, CardsTop + k * (TaskCard.CardHeight + CardGap), PickerWidth, TaskCard.CardHeight);
            card.Click += delegate { Selected = card.Task; };
            cards[k] = card;
            Controls.Add(card);
        }
        ShowCategory(0);
    }

    // Kategori haplarını yazılarının genişliğine göre paylaştırarak bir satıra dizer.
    private void AddChips()
    {
        int[] text = new int[chips.Length];
        int sum = 0;
        for (int c = 0; c < chips.Length; c++)
        {
            text[c] = TextRenderer.MeasureText(Lang.T(TaskCategories.ShortName(c)), Theme.BodyBold).Width;
            sum += text[c];
        }
        int spare = Math.Max(0, PickerWidth - sum - ChipGap * (chips.Length - 1)) / chips.Length;
        int x = 0;
        for (int c = 0; c < chips.Length; c++)
        {
            int category = c;
            int w = c == chips.Length - 1 ? PickerWidth - x : text[c] + spare;
            chips[c] = new PillButton();
            chips[c].Configure(Lang.T(TaskCategories.ShortName(c)), Theme.NeutralGradient, w);
            chips[c].Bounds = new Rectangle(x, 0, w, ChipHeight);
            chips[c].Click += delegate { ShowCategory(category); };
            Controls.Add(chips[c]);
            x += w + ChipGap;
        }
    }

    // Kategorinin kartlarını gösterir; fazla kartları gizler, boyu kart sayısına uydurur, gösterilen hapı kategori rengine boyar.
    private void ShowCategory(int category)
    {
        shownCategory = category;
        TaskKind[] tasks = TaskCategories.Tasks(category);
        Height = CardsTop + tasks.Length * (TaskCard.CardHeight + CardGap);
        Color[] accent = TaskCategories.Accent(category);
        for (int k = 0; k < cards.Length; k++)
        {
            cards[k].Visible = k < tasks.Length;
            if (k < tasks.Length)
            {
                cards[k].Bind(tasks[k], accent);
                cards[k].Selected = tasks[k] == selected;
            }
        }
        for (int c = 0; c < chips.Length; c++)
        {
            chips[c].Colors = c == category ? TaskCategories.Accent(c) : Theme.NeutralGradient;
            chips[c].Invalidate();
        }
        Invalidate();
    }

    /// <summary>Kategori başlığını çizer: solda renk şeridi, simge ve tam ad; sağda soluk renkle seçili görev.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        Color[] accent = TaskCategories.Accent(shownCategory);
        RectangleF bar = new RectangleF(2f, HeaderTop + 3f, 4f, 14f);
        using (System.Drawing.Drawing2D.LinearGradientBrush b = Theme.Gradient(bar, accent[0], accent[1], 90f))
            g.FillRectangle(b, bar);
        string name = TaskCategories.Icon(shownCategory) + "  " + Lang.T(TaskCategories.Name(shownCategory));
        Rectangle row = new Rectangle(12, HeaderTop, PickerWidth - 14, 20);
        TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(g, name, Theme.BodyBold, row, Theme.Ink, left);
        int used = TextRenderer.MeasureText(name, Theme.BodyBold).Width + 12;
        string chosen = Lang.T("Seçili: ") + Lang.T(ScenarioTexts.Title(selected));
        Rectangle rest = new Rectangle(row.X + used, row.Y, Math.Max(0, row.Width - used), row.Height);
        TextRenderer.DrawText(g, chosen, Theme.Body, rest, Theme.Muted,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}
