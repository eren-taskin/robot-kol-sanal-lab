using System;
using System.Windows.Forms;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// "Görev" sekmesi: görev seçimi ve parametreleri. Görev üstteki kategorili seçiciden (<see cref="TaskPicker"/>)
/// seçilir. Açılar derece, konumlar milimetre olarak girilir; oturuma radyan ve metre yazılır. Seçilen göreve göre
/// yalnız ilgili kutular görünür. Çember ve al-bırak ayarları <see cref="CirclePickPanel"/> içindedir.
/// </summary>
public partial class TaskPanel : UserControl
{
    private const double Deg = Math.PI / 180.0;
    private const int FirstRowTop = 40;   // tasarımcıda görev listesinin altındaki ilk satırın yeri, piksel
    private const int PickerTop = 8, PickerGap = 10;

    // x, y, z kutuları Kartezyende hedefi, çemberde merkezi gösterir. İkisi ayrı tutulur ve görev değişince
    // kutular ilgili noktayla doldurulur; yoksa Kartezyen hedef farkında olmadan çember merkezi olurdu.
    private Point3 cartesianTarget = new Point3(0.0, 0.0, 0.0);
    private Point3 circleCenter = new Point3(0.0, 0.0, 0.0);
    private TaskKind shownTask = TaskKind.JointQuintic;
    private readonly ScenarioPanel scenarioPanel = new ScenarioPanel();   // A→B taşıma ve çizim ayarları
    private readonly TaskPicker picker = new TaskPicker();               // kategorili görev seçici
    private int pickerHeight;                                            // seçicinin son boyu (kaydırma farkı için)

    /// <summary>Kontrolleri kurar; seçiciyi en üste koyar ve tasarımcıdaki satırları onun altına kaydırır.</summary>
    public TaskPanel()
    {
        InitializeComponent();
        scenarioPanel.Location = new System.Drawing.Point(0, FirstRowTop);
        scenarioPanel.Visible = false;
        Controls.Add(scenarioPanel);
        int shift = PickerTop + picker.Height + PickerGap - FirstRowTop;
        foreach (Control c in Controls)
            c.Top += shift;
        picker.Location = new System.Drawing.Point(8, PickerTop);
        picker.SelectedChanged += picker_SelectedChanged;
        pickerHeight = picker.Height;
        picker.SizeChanged += picker_SizeChanged;
        Controls.Add(picker);
    }

    // Seçici başka kategoriyi gösterince boyu değişir; altındaki satırlar aynı miktar kayar, arada boşluk kalmaz.
    private void picker_SizeChanged(object sender, EventArgs e)
    {
        int delta = picker.Height - pickerHeight;
        pickerHeight = picker.Height;
        if (delta == 0)
            return;
        foreach (Control c in Controls)
        {
            if (c != picker)
                c.Top += delta;
        }
    }

    /// <summary>Oturumdaki görev ayarlarını kontrollere yazar.</summary>
    public void LoadFrom(LabSession session)
    {
        ClosedLoopSettings c = session.Closed;
        picker.Selected = c.Task;   // değişim olayı eski kutu değerlerini saklar; hemen aşağıda üzerine yazılır
        cartesianTarget = c.CartesianTarget;
        circleCenter = c.CircleCenter;
        shownTask = c.Task;
        NumericBox.Set(numQ1, c.TargetQRad[0] / Deg);
        NumericBox.Set(numQ2, c.TargetQRad[1] / Deg);
        NumericBox.Set(numQ3, c.TargetQRad[2] / Deg);
        NumericBox.Set(numQ4, c.TargetQRad[3] / Deg);
        ShowPoint(c.Task == TaskKind.Circle ? circleCenter : cartesianTarget);
        NumericBox.Set(numPitchDeg, c.PitchRad / Deg);
        chkElbowUp.Checked = c.ElbowUp;
        NumericBox.Set(numStartS, c.StartTimeS);
        NumericBox.Set(numDurationS, c.MotionDurationS);
        circlePickPanel.LoadFrom(c);
        scenarioPanel.LoadFrom(c);
        UpdateVisible();
    }

    /// <summary>Kontrollerdeki değerleri oturuma yazar. x, y, z kutuları çemberde merkezi, Kartezyende hedefi verir.</summary>
    public void ApplyTo(LabSession session)
    {
        ClosedLoopSettings c = session.Closed;
        c.Task = picker.Selected;
        c.TargetQRad = new double[] { (double)numQ1.Value * Deg, (double)numQ2.Value * Deg, (double)numQ3.Value * Deg, (double)numQ4.Value * Deg };
        KeepPoint();
        c.CartesianTarget = cartesianTarget;
        c.CircleCenter = circleCenter;
        c.PitchRad = (double)numPitchDeg.Value * Deg;
        c.ElbowUp = chkElbowUp.Checked;
        c.StartTimeS = (double)numStartS.Value;
        c.MotionDurationS = (double)numDurationS.Value;
        circlePickPanel.ApplyTo(c);
        scenarioPanel.ApplyTo(c);
    }

    // Seçici başka bir göreve geçince kutulardaki noktayı saklar ve yeni görevin ayarlarını gösterir.
    private void picker_SelectedChanged(object sender, EventArgs e)
    {
        KeepPoint();
        shownTask = picker.Selected;
        ShowPoint(shownTask == TaskKind.Circle ? circleCenter : cartesianTarget);
        UpdateVisible();
    }

    // Kutulardaki x, y, z (mm) değerini, kutuların o an gösterdiği noktaya (hedef veya merkez) yazar.
    private void KeepPoint()
    {
        Point3 p = new Point3((double)numX.Value / 1000.0, (double)numY.Value / 1000.0, (double)numZ.Value / 1000.0);
        if (shownTask == TaskKind.Circle)
            circleCenter = p;
        else if (shownTask == TaskKind.Cartesian)
            cartesianTarget = p;
    }

    private void ShowPoint(Point3 p)
    {
        NumericBox.Set(numX, p.X * 1000.0);
        NumericBox.Set(numY, p.Y * 1000.0);
        NumericBox.Set(numZ, p.Z * 1000.0);
    }

    // Eklem görevlerinde açılar, Kartezyen ve çemberde x, y, z ve eğim; süre T yalnız noktadan noktaya görevlerde.
    // A→B taşıma ve çizimde yalnız ScenarioPanel görünür (yol planı kendi noktalarını ve sürelerini taşır).
    private void UpdateVisible()
    {
        TaskKind task = picker.Selected;
        bool plan = task == TaskKind.PickPlace || task == TaskKind.Drawing || task == TaskKind.Basketball || task == TaskKind.BoxDrop
            || task == TaskKind.Obstacle || task == TaskKind.JamPacking || task == TaskKind.Stack
            || task == TaskKind.Door;
        bool joint = task == TaskKind.JointStep || task == TaskKind.JointQuintic;
        bool circle = task == TaskKind.Circle;
        scenarioPanel.Visible = plan;
        circlePickPanel.Visible = lblStart.Visible = numStartS.Visible = !plan;
        if (plan)
            scenarioPanel.ShowFor(task);
        lblAngles.Visible = numQ1.Visible = numQ2.Visible = numQ3.Visible = numQ4.Visible = joint;
        lblXyz.Visible = numX.Visible = numY.Visible = numZ.Visible = !joint && !plan;
        lblPitch.Visible = numPitchDeg.Visible = chkElbowUp.Visible = !joint && !plan;
        lblXyz.Text = Lang.T(circle ? "Çember merkezi x, y, z (mm):" : "Hedef x, y, z (mm):");
        lblDuration.Visible = numDurationS.Visible = task == TaskKind.JointQuintic || task == TaskKind.Cartesian;
        circlePickPanel.ShowCircle(circle);
    }
}
