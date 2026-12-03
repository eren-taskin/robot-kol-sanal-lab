using System;
using System.Collections.Generic;
using System.Windows.Forms;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// "Ortam ve yük" sekmesi: hazır ortam seçimi, düzenlenebilir g, yük kütlesi ve bozucu (otomatik dürtme). Dürtme
/// satırları tasarımcıda değil kurucuda eklenir.
/// </summary>
public partial class EnvironmentPanel : UserControl
{
    private readonly List<GravityEnvironment> presets = GravityEnvironment.Presets();
    private readonly CheckBox chkPush = new CheckBox();
    private readonly NumericUpDown numPushS = new NumericUpDown();

    /// <summary>Kontrolleri kurar ve açılır listeyi beş hazır ortamla doldurur.</summary>
    public EnvironmentPanel()
    {
        InitializeComponent();
        for (int i = 0; i < presets.Count; i++)
            cmbEnvironment.Items.Add(presets[i]);
        AddPushRows();
    }

    // Bozucu bölümü: başlık, "otomatik dürtme" kutusu ve dürtme anı.
    private void AddPushRows()
    {
        Label title = new Label();
        title.Text = "Bozucu: kola dürtme";
        title.Font = Theme.BodyBold;
        title.ForeColor = Theme.Accent;
        title.AutoSize = true;
        title.Location = new System.Drawing.Point(8, 184);
        chkPush.Text = "Otomatik dürtme (her koşuda aynı anda)";
        chkPush.AutoSize = true;
        chkPush.Location = new System.Drawing.Point(8, 208);
        Label at = new Label();
        at.Text = "Dürtme anı (s):";
        at.AutoSize = true;
        at.Location = new System.Drawing.Point(8, 240);
        numPushS.DecimalPlaces = 2;
        numPushS.Maximum = 600m;
        numPushS.Increment = 0.5m;
        numPushS.Location = new System.Drawing.Point(120, 236);
        numPushS.Size = new System.Drawing.Size(100, 23);
        Controls.Add(title);
        Controls.Add(chkPush);
        Controls.Add(at);
        Controls.Add(numPushS);
        Height = 280;
    }

    /// <summary>Oturumdaki ortamı ve yükü kontrollere yazar.</summary>
    public void LoadFrom(LabSession session)
    {
        for (int i = 0; i < presets.Count; i++)
        {
            if (presets[i].Name == session.Environment.Name)
                cmbEnvironment.SelectedIndex = i;
        }
        NumericBox.Set(numGravity, session.Environment.GravityMps2);
        NumericBox.Set(numPayload, session.Payload.MassKg);
        chkPush.Checked = session.Closed.PushEnabled;
        NumericBox.Set(numPushS, session.Closed.PushTimeS);
    }

    /// <summary>Kontrollerdeki değerleri oturuma yazar. g kutusu elle değiştirildiyse o değer kullanılır.</summary>
    public void ApplyTo(LabSession session)
    {
        string name = cmbEnvironment.SelectedIndex >= 0 ? presets[cmbEnvironment.SelectedIndex].Name : "Özel";
        session.Environment = new GravityEnvironment(name, (double)numGravity.Value);
        session.Payload = new Payload((double)numPayload.Value);
        session.Closed.PushEnabled = chkPush.Checked;
        session.Closed.PushTimeS = (double)numPushS.Value;
    }

    // Hazır ortam seçilince g kutusuna o ortamın değeri yazılır; öğrenci sonra bunu değiştirebilir.
    private void cmbEnvironment_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (cmbEnvironment.SelectedIndex >= 0)
            NumericBox.Set(numGravity, presets[cmbEnvironment.SelectedIndex].GravityMps2);
    }
}
