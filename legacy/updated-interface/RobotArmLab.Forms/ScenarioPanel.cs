using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Forms;

/// <summary>
/// Görev sekmesinin plan görevleri ayarları: blok kütlesi ve yeri, şekil, yazı, pota, kaide, engel, bant, kapı
/// (ScenarioPanel.Door.cs) ve başlangıca yaklaşma süresi. Altında görevin bir turunun süresi yazar (Core'daki ClosedLoopBuilder.PlanDurationS); koşu süresi
/// (Çözücü sekmesi) en az bu kadar olmalıdır. TaskPanel'in tasarımcı dosyası 250 satırı aşmasın diye ayrıdır.
/// </summary>
public partial class ScenarioPanel : UserControl
{
    private readonly Label lblInfo = new Label();
    private readonly Label lblBlock = new Label();
    private readonly NumericUpDown numBlockKg = new NumericUpDown();
    private readonly Label lblShape = new Label();
    private readonly ComboBox cmbShape = new ComboBox();
    private readonly Label lblText = new Label();
    private readonly TextBox txtText = new TextBox();
    private readonly NumericUpDown numApproachS = new NumericUpDown();
    private readonly Label lblHoopDist = new Label(), lblHoopHeight = new Label(), lblBall = new Label(), lblPedestal = new Label();
    private readonly NumericUpDown numPedestalMm = new NumericUpDown();
    private readonly Label lblObstacle = new Label();
    private readonly NumericUpDown numObstacleMm = new NumericUpDown();
    private readonly CheckBox chkAvoid = new CheckBox();
    private readonly Label lblBelt = new Label();
    private readonly NumericUpDown numBeltMmS = new NumericUpDown();
    private readonly NumericUpDown numHoopDistMm = new NumericUpDown(), numHoopHeightMm = new NumericUpDown(), numBallKg = new NumericUpDown();
    private readonly Label lblDuration = new Label();
    private readonly Label lblStart = new Label();
    private readonly NumericUpDown numStartXMm = new NumericUpDown(), numStartYMm = new NumericUpDown();
    private const int InfoExtra = 18;   // dar panelde uzun açıklama bir satır fazla tutar; alttaki satırlar bu kadar iner, piksel
    private TaskKind task = TaskKind.PickPlace;
    private List<double[]> sketch = new List<double[]>();   // serbest çizim (süre hesabı için; çizim tahtası değiştirir)

    /// <summary>Kontrolleri satır satır yerleştirir.</summary>
    public ScenarioPanel()
    {
        Size = new System.Drawing.Size(350, 290);   // Görev sekmesinin dar düzeninde yatay kaydırma çıkmasın
        Place(lblInfo, 8, 2, 336, 72);
        lblInfo.Font = new System.Drawing.Font("Segoe UI", 8.75f);
        Row(lblBlock, "Blok kütlesi (kg):", numBlockKg, 76);
        numBlockKg.DecimalPlaces = 2;
        numBlockKg.Increment = 0.05m;
        numBlockKg.Maximum = 0.5m;
        Row(lblShape, "Şekil:", cmbShape, 76);
        cmbShape.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbShape.Items.AddRange(new object[] { "Kare", "Üçgen", "Yıldız", "Yazı", "Serbest çizim" });
        Row(lblText, "Yazı (en çok 10 karakter):", txtText, 108);
        txtText.MaxLength = DrawingPlan.MaxTextLength;
        BasketRows();
        Label lblApproach = new Label();
        Row(lblApproach, "Başlangıca yaklaşma (s):", numApproachS, 172);
        numApproachS.DecimalPlaces = 1;
        numApproachS.Minimum = 0.1m;
        numApproachS.Maximum = 20m;
        Place(lblDuration, 8, 208, 336, 70);
        lblDuration.ForeColor = Theme.Accent;
        numBlockKg.ValueChanged += Changed;
        cmbShape.SelectedIndexChanged += Changed;
        txtText.TextChanged += Changed;
        numApproachS.ValueChanged += Changed;
        foreach (Control c in Controls)
            c.Top += c == lblInfo ? 0 : InfoExtra;
        lblInfo.Height += InfoExtra;
        Height += InfoExtra;
    }

    // Basket satırları: pota uzaklığı ve yüksekliği (mm), top kütlesi (kg).
    private void BasketRows()
    {
        Row(lblHoopDist, "Pota uzaklığı (mm):", numHoopDistMm, 76);
        numHoopDistMm.Minimum = 250m;
        numHoopDistMm.Maximum = 700m;
        numHoopDistMm.Increment = 10m;
        Row(lblHoopHeight, "Çember yüksekliği (mm):", numHoopHeightMm, 108);
        numHoopHeightMm.Minimum = 100m;
        numHoopHeightMm.Maximum = 400m;
        numHoopHeightMm.Increment = 10m;
        Row(lblBall, "Top kütlesi (kg):", numBallKg, 140);
        numBallKg.DecimalPlaces = 3;
        numBallKg.Increment = 0.01m;
        numBallKg.Maximum = 0.5m;
        Row(lblPedestal, "Kaide yüksekliği (mm):", numPedestalMm, 108);
        numPedestalMm.Maximum = 300m;
        numPedestalMm.Increment = 10m;
        numPedestalMm.ValueChanged += Changed;
        Row(lblObstacle, "Engel yüksekliği (mm):", numObstacleMm, 108);
        numObstacleMm.Maximum = 300m;
        numObstacleMm.Increment = 10m;
        numObstacleMm.ValueChanged += Changed;
        chkAvoid.Text = "Engelden kaçın (üstünden aşır)";
        Place(chkAvoid, 8, 140, 330, 24);
        chkAvoid.CheckedChanged += Changed;
        Row(lblBelt, "Bant hızı (mm/s):", numBeltMmS, 108);
        numBeltMmS.Minimum = 5m;
        numBeltMmS.Maximum = 100m;
        numBeltMmS.Increment = 5m;
        numBeltMmS.ValueChanged += Changed;
        numHoopDistMm.ValueChanged += Changed;
        numHoopHeightMm.ValueChanged += Changed;
        numBallKg.ValueChanged += Changed;
        StartRow();
        DoorRows();
    }

    // Bloğun başlangıç yeri: x ve y (mm), A→B taşımada ve kutuya bırakmada.
    private void StartRow()
    {
        lblStart.Text = "Blok yeri x / y (mm):";
        Place(lblStart, 8, 143, 170, 20);
        Place(numStartXMm, 184, 140, 76, 23);
        Place(numStartYMm, 264, 140, 76, 23);
        NumericUpDown[] boxes = { numStartXMm, numStartYMm };
        for (int k = 0; k < 2; k++)
        {
            boxes[k].Minimum = -400m;
            boxes[k].Maximum = 400m;
            boxes[k].Increment = 10m;
            boxes[k].ValueChanged += Changed;
        }
    }

    /// <summary>Ayarlardaki değerleri kontrollere yazar.</summary>
    public void LoadFrom(ClosedLoopSettings c)
    {
        sketch = c.Sketch;
        NumericBox.Set(numBlockKg, c.BlockMassKg);
        cmbShape.SelectedIndex = (int)c.DrawingShape;
        txtText.Text = c.DrawingText;
        NumericBox.Set(numApproachS, c.PlanApproachS);
        NumericBox.Set(numHoopDistMm, c.HoopDistanceM * 1000.0);
        NumericBox.Set(numHoopHeightMm, c.HoopHeightM * 1000.0);
        NumericBox.Set(numBallKg, c.BallMassKg);
        NumericBox.Set(numPedestalMm, c.BoxPedestalM * 1000.0);
        NumericBox.Set(numObstacleMm, c.ObstacleHeightM * 1000.0);
        chkAvoid.Checked = c.AvoidObstacle;
        NumericBox.Set(numBeltMmS, c.BeltSpeedMps * 1000.0);
        NumericBox.Set(numStartXMm, c.BlockStartXM * 1000.0);
        NumericBox.Set(numStartYMm, c.BlockStartYM * 1000.0);
        LoadDoor(c);
    }

    /// <summary>Kontrollerdeki değerleri ayarlara yazar.</summary>
    public void ApplyTo(ClosedLoopSettings c)
    {
        c.BlockMassKg = (double)numBlockKg.Value;
        c.DrawingShape = (DrawingShape)Math.Max(0, cmbShape.SelectedIndex);
        c.DrawingText = txtText.Text;
        c.PlanApproachS = (double)numApproachS.Value;
        c.HoopDistanceM = (double)numHoopDistMm.Value / 1000.0;
        c.HoopHeightM = (double)numHoopHeightMm.Value / 1000.0;
        c.BallMassKg = (double)numBallKg.Value;
        c.BoxPedestalM = (double)numPedestalMm.Value / 1000.0;
        c.ObstacleHeightM = (double)numObstacleMm.Value / 1000.0;
        c.AvoidObstacle = chkAvoid.Checked;
        c.BeltSpeedMps = (double)numBeltMmS.Value / 1000.0;
        c.BlockStartXM = (double)numStartXMm.Value / 1000.0;
        c.BlockStartYM = (double)numStartYMm.Value / 1000.0;
        ApplyDoor(c);
    }

    /// <summary>Seçilen göreve göre ilgili satırları gösterir (taşımada blok, çizimde şekil ve yazı, baskette pota ve top).</summary>
    public void ShowFor(TaskKind kind)
    {
        task = kind;
        bool box = kind == TaskKind.BoxDrop, obstacle = kind == TaskKind.Obstacle;
        bool conveyor = kind == TaskKind.JamPacking, stack = kind == TaskKind.Stack;
        bool pick = kind == TaskKind.PickPlace || box || obstacle || conveyor || stack;
        bool draw = kind == TaskKind.Drawing, basket = kind == TaskKind.Basketball;
        lblBlock.Visible = numBlockKg.Visible = pick;
        lblPedestal.Visible = numPedestalMm.Visible = box;
        lblObstacle.Visible = numObstacleMm.Visible = chkAvoid.Visible = obstacle;
        lblBelt.Visible = numBeltMmS.Visible = conveyor;
        lblStart.Visible = numStartXMm.Visible = numStartYMm.Visible = kind == TaskKind.PickPlace || box;
        lblShape.Visible = cmbShape.Visible = draw;
        lblText.Visible = txtText.Visible = draw && cmbShape.SelectedIndex == (int)DrawingShape.Text;
        lblHoopDist.Visible = numHoopDistMm.Visible = lblHoopHeight.Visible = numHoopHeightMm.Visible = basket;
        lblBall.Visible = numBallKg.Visible = basket;
        ShowDoorRows(kind == TaskKind.Door);
        lblInfo.Text = Lang.T(ScenarioTexts.Info(kind));
        ShowDuration();
    }

    private void Changed(object sender, EventArgs e)
    {
        if (sender == cmbShape)
            lblText.Visible = txtText.Visible = task == TaskKind.Drawing && cmbShape.SelectedIndex == (int)DrawingShape.Text;
        ShowDuration();
    }

    // Görevin bir turunun süresi (koşu süresi en az bu kadar olmalıdır); kol görevi yapamıyorsa kırmızıyla nedeni.
    private void ShowDuration()
    {
        ClosedLoopSettings c = new ClosedLoopSettings();
        c.Task = task;
        ApplyTo(c);
        c.Sketch = sketch;
        string why = TaskFeasibility.Explain(c, RobotArmLab.Core.Model.ArmParameters.Default());
        double t = why.Length > 0 ? double.NaN : ClosedLoopBuilder.PlanDurationS(c);
        if (why.Length == 0 && double.IsNaN(t))
            why = task == TaskKind.Basketball ? "Pota bu konumda erişilemiyor (eklem hızı sınırı 4,8 rad/s)."
                : c.DrawingShape == DrawingShape.Freehand ? "Serbest çizim boş: önce çizim tahtasında bir şey çizin."
                : "Yazı geçersiz: desteklenmeyen karakter var ya da yazı boş.";
        lblDuration.ForeColor = why.Length > 0 ? Theme.Crit : Theme.Accent;
        lblDuration.Text = why.Length > 0 ? "⚠ " + Lang.Phrase(why)
            : Lang.T("Görevin süresi ≈ ") + t.ToString("0.0", CultureInfo.CurrentCulture) + " s" + DurationNote();
    }

    private void Row(Label label, string text, Control input, int y)
    {
        label.Text = text;
        Place(label, 8, y + 3, 170, 20);
        Place(input, 184, y, 156, 23);
    }

    private void Place(Control c, int x, int y, int w, int h)
    {
        c.Location = new System.Drawing.Point(x, y);
        c.Size = new System.Drawing.Size(w, h);
        Controls.Add(c);
    }
}
