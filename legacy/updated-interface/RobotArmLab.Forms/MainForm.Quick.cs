using System;
using System.Windows.Forms;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Forms;

/// <summary>
/// Hızlı görev çubuğu: tek tıkla görev başlatır. "Yaz" kutudaki metni kolun tutucusundaki kalemle kâğıda yazdırır
/// (Enter da aynısını yapar); görevlerin kendisi kategori menülerindedir (MainForm.TaskMenus.cs). Her görev kapalı
/// çevrimi açar, görevi ve koşu süresini (görevin süresi + 1 s) oturuma yazar, sekmelerdeki kontrolleri günceller,
/// sonra Sıfırla + Başlat yapar. Kontrolcü seçimi (Kontrol sekmesi) değişmez.
/// </summary>
public partial class MainForm
{
    private void btnWrite_Click(object sender, EventArgs e)
    {
        string text = txtQuick.Text.Trim();
        if (text.Length == 0)
        {
            lblStatus.Text = Lang.T("Yazılacak bir metin girin (en çok 10 karakter).");
            return;
        }
        RunQuickTask(TaskKind.Drawing, DrawingShape.Text, text);
    }

    // Kutuda Enter'a basmak "Yaz" ile aynıdır.
    private void txtQuick_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
            return;
        e.SuppressKeyPress = true;
        btnWrite_Click(sender, e);
    }

    // Görev olmayan hızlı eylem: koşu sürerken kola bir dürtme uygular (durum yazısından önce dizilir).
    private void AddPushButton()
    {
        AddQuickButton(Lang.T("💥  Kola dürt"), new System.Drawing.Color[] { Theme.Crit, Theme.HotGradient[1] }, 126,
            delegate { session.Push(); ShowState(false); });
    }

    // Çizim tahtasını açar; "Kola çizdir" denirse çizimi kaydeder ve serbest çizim görevini başlatır.
    private void OpenSketch()
    {
        using (SketchDialog d = new SketchDialog(session.Closed.Sketch))
        {
            if (d.ShowDialog(this) != DialogResult.OK)
                return;
            session.Closed.Sketch = d.Strokes();
        }
        RunQuickTask(TaskKind.Drawing, DrawingShape.Freehand, session.Closed.DrawingText);
    }

    // Hızlı görev çubuğuna, durum yazısının önüne bir düğme ekler ve düğmeyi döndürür.
    private PillButton AddQuickButton(string text, System.Drawing.Color[] colors, int width, EventHandler click)
    {
        PillButton b = new PillButton();
        b.Configure(text, colors, width);
        b.Click += click;
        quickBar.Controls.Add(b);
        quickBar.Controls.SetChildIndex(b, quickBar.Controls.GetChildIndex(lblStatus));
        return b;
    }

    // Görevi kurar ve başlatır. Kol görevi yapamıyorsa (erişemiyor, yazı çizilemiyor ...) koşu başlamaz, neden sahnede yazar.
    private void RunQuickTask(TaskKind task, DrawingShape shape, string text)
    {
        timer.Stop();
        ApplyControlsToSession();
        session.ClosedLoop = true;
        session.Closed.Task = task;
        session.Closed.DrawingShape = shape;
        session.Closed.DrawingText = text;
        double planS = ClosedLoopBuilder.PlanDurationS(session.Closed);
        if (!double.IsNaN(planS))
            session.DurationS = Math.Ceiling(planS) + 1.0;   // kurulamıyorsa Sıfırla nedenini sahnede gösterir
        if (task == TaskKind.Door && session.Closed.DoorAutoPressS < 0.0)
            session.DurationS = Math.Max(session.DurationS, ManualDoorRunS);   // zile elle basılacak: birkaç döngüye yetsin
        LoadControlsFromSession();
        settingsPages.Select(taskPanel);
        if (ResetFromControls())
            btnStart_Click(sender: null, e: EventArgs.Empty);
    }
}
