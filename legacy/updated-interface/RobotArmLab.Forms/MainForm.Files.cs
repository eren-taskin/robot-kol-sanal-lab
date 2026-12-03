using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// Deney dosyaları: "Deney ayarları" kartının altındaki iki düğme bütün ayarları bir JSON dosyasına kaydeder ve
/// dosyadan geri yükler (bkz. Core'daki ScenarioFile). Yüklenince kontroller dolar ve koşu sıfırlanır.
/// </summary>
public partial class MainForm
{
    // Ayarlar kartının altına "Deneyi kaydet" ve "Deney aç" düğmelerini ekler.
    private void AddScenarioButtons()
    {
        FlowLayoutPanel row = new FlowLayoutPanel();
        row.Dock = DockStyle.Bottom;
        row.Height = 46;
        row.Padding = new Padding(0, 8, 0, 0);
        row.BackColor = Theme.Panel;
        PillButton save = new PillButton();
        save.Configure("💾  " + Lang.T("Deneyi kaydet"), Theme.NeutralGradient, 170);
        save.Click += delegate { SaveScenario(); };
        PillButton open = new PillButton();
        open.Configure("📂  " + Lang.T("Deney aç"), Theme.MainGradient, 150);
        open.Click += delegate { OpenScenario(); };
        row.Controls.Add(save);
        row.Controls.Add(open);
        cardSettings.Controls.Add(row);
    }

    private void SaveScenario()
    {
        ApplyControlsToSession();
        using (SaveFileDialog d = new SaveFileDialog())
        {
            d.Filter = Lang.T("Deney dosyası (*.json)|*.json");
            d.FileName = "deney.json";
            if (d.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                using (StreamWriter w = new StreamWriter(d.FileName, false, new UTF8Encoding(false)))
                    ScenarioFile.Save(session, w);
                lblStatus.Text = Lang.T("Deney kaydedildi: ") + Path.GetFileName(d.FileName);
            }
            catch (IOException ex) { ShowFileError(ex.Message); }
            catch (UnauthorizedAccessException ex) { ShowFileError(ex.Message); }
        }
    }

    private void OpenScenario()
    {
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Filter = Lang.T("Deney dosyası (*.json)|*.json");
            if (d.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                using (StreamReader r = new StreamReader(d.FileName, Encoding.UTF8))
                    LoadScenario(r, Path.GetFileName(d.FileName));
            }
            catch (IOException ex) { ShowFileError(ex.Message); }
            catch (UnauthorizedAccessException ex) { ShowFileError(ex.Message); }
        }
    }

    // Deneyi okur; sorun yoksa kontrolleri doldurur ve koşuyu sıfırlar (başlatmaz).
    private void LoadScenario(TextReader reader, string name)
    {
        timer.Stop();
        string error = ScenarioFile.Load(reader, session);
        if (error.Length > 0)
        {
            MessageBox.Show(this, error, Lang.T("Deney aç"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        LoadControlsFromSession();
        RestoreRun();
        if (ResetFromControls())
            lblStatus.Text = Lang.T("Deney yüklendi: ") + name;
    }

    private void ShowFileError(string message)
    {
        MessageBox.Show(this, Lang.T("Dosya okunamadı veya yazılamadı: ") + message, Lang.T("Deney dosyası"), MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
