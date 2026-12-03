using System;
using System.Windows.Forms;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Görev sekmesinin restoran kapısı ayarları: müşteri sayısı, zilin kendiliğinden çaldığı an ve "zile ben basacağım"
/// seçeneği. İşaretliyse zil yalnız hızlı çubuktaki "Zile bas" düğmesiyle çalar (ayarlarda zil anı negatif yazılır).
/// Satırlar diğer görevlerin satırlarıyla aynı yerlerdedir; kapı görevi dışında gizlidir.
/// </summary>
public partial class ScenarioPanel
{
    private const double ShownBellS = 1.0;      // zil elle seçiliyken kutuda gösterilen zil anı, s
    private const double ManualBellS = -1.0;    // ayarlarda "zil yalnız düğmeyle" anlamına gelen negatif değer, s
    private const decimal MaxBellS = 30m;       // zil anı kutusunun üst sınırı, s
    private const decimal BellStepS = 0.5m;     // zil anı kutusunun artışı, s

    private readonly Label lblCustomers = new Label(), lblBell = new Label();
    private readonly NumericUpDown numCustomers = new NumericUpDown(), numBellS = new NumericUpDown();
    private readonly CheckBox chkManualBell = new CheckBox();

    // Kapı satırlarını kurar (y = 76, 108, 140; bu satırlar kapı görevinde başka görevlerce kullanılmaz).
    private void DoorRows()
    {
        Row(lblCustomers, "Müşteri sayısı:", numCustomers, 76);
        numCustomers.Minimum = 1m;
        numCustomers.Maximum = CustomerGroup.MaxCount;
        numCustomers.DecimalPlaces = 0;
        Row(lblBell, "Zil anı (s):", numBellS, 108);
        numBellS.Minimum = 0m;
        numBellS.Maximum = MaxBellS;
        numBellS.DecimalPlaces = 1;
        numBellS.Increment = BellStepS;
        chkManualBell.Text = "Zile ben basacağım (otomatik zil yok)";
        Place(chkManualBell, 8, 140, 330, 24);
        numCustomers.ValueChanged += Changed;
        numBellS.ValueChanged += Changed;
        chkManualBell.CheckedChanged += delegate(object sender, EventArgs e)
        {
            numBellS.Enabled = !chkManualBell.Checked;
            Changed(sender, e);
        };
    }

    // Ayarlardaki kapı değerlerini kutulara yazar.
    private void LoadDoor(ClosedLoopSettings c)
    {
        NumericBox.Set(numCustomers, c.DoorCustomers);
        bool manual = c.DoorAutoPressS < 0.0;
        chkManualBell.Checked = manual;
        NumericBox.Set(numBellS, manual ? ShownBellS : c.DoorAutoPressS);
        numBellS.Enabled = !manual;
    }

    // Kutulardaki kapı değerlerini ayarlara yazar.
    private void ApplyDoor(ClosedLoopSettings c)
    {
        c.DoorCustomers = (int)numCustomers.Value;
        c.DoorAutoPressS = chkManualBell.Checked ? ManualBellS : (double)numBellS.Value;
    }

    // Kapı satırlarını gösterir ya da gizler.
    private void ShowDoorRows(bool door)
    {
        lblCustomers.Visible = numCustomers.Visible = lblBell.Visible = numBellS.Visible = chkManualBell.Visible = door;
    }

    // Süre metninin göreve özgü eki: bir turun ne olduğu; kapıda zil elle ise koşu süresinin nasıl kurulduğu.
    private string DurationNote()
    {
        string what = task == TaskKind.PickPlace ? " (bir A→B→A turu, sonra tekrarlar)"
            : task == TaskKind.Basketball ? " (atış ve topun uçuşu)"
            : task == TaskKind.Door ? " (bir aç-tut-kapat döngüsü)" : "";
        string note = Lang.T(what) + Lang.T(". Çözücü sekmesindeki Süre en az bu kadar olmalıdır.");
        if (task == TaskKind.Door && chkManualBell.Checked)
            note += Lang.T(" Zile siz basacaksınız: hızlı çubuktan başlatınca koşu süresi " + MainForm.ManualDoorRunS + " s olur.");
        return note;
    }
}
