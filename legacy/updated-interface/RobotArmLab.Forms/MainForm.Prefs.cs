using System.Drawing;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// Başlık çubuğundaki tercih düğmeleri: dil (TR / EN) ve tema (açık / koyu). Düğmeye basılınca tercih kaydedilir,
/// koşu duraklatılır ve pencere aynı oturumla yeniden kurulur (bkz. Program); ayarlar ve geçmiş kaybolmaz.
/// </summary>
public partial class MainForm
{
    /// <summary>Pencere dil veya tema değiştiği için mi kapandı (Program pencereyi yeniden kurar).</summary>
    public bool RestartRequested { get; private set; }

    // Dil ve tema düğmelerini başlık çubuğunun en sağına ekler.
    private void AddPreferenceButtons()
    {
        PillButton language = new PillButton();
        language.Configure(Lang.Current == Language.Turkish ? "🌐  EN" : "🌐  TR", Theme.NeutralGradient, 78);
        language.Click += delegate { Restart(ui.Dark, Lang.Current == Language.Turkish ? Language.English : Language.Turkish); };
        PillButton theme = new PillButton();
        theme.Configure(Theme.Dark ? "☀  " + Lang.T("Açık") : "☾  " + Lang.T("Koyu"), Theme.NeutralGradient, 96);
        theme.Click += delegate { Restart(!ui.Dark, ui.Language); };
        language.Margin = new Padding(10, 0, 8, 0);
        headerTools.Controls.Add(language);
        headerTools.Controls.Add(theme);
    }

    // Tercihi kaydeder ve pencereyi yeniden kurdurur.
    private void Restart(bool dark, Language language)
    {
        timer.Stop();
        ApplyControlsToSession();
        ui.Dark = dark;
        ui.Language = language;
        ui.Save();
        RestartRequested = true;
        Close();
    }

    // Yeniden kurulan pencerede önceki koşunun izini, grafiklerini ve görev çizimlerini geri getirir.
    private void RestoreRun()
    {
        plotData.Parameters = session.Parameters;
        plotData.Append(session.History);
        trail.PathEnabled = RobotArmLab.Core.Session.ToolTrail.ShowsPath(session);
        trail.Append(session.History, session.TaskStatus);
        scopes.SetClosedLoop(session.ClosedLoop);
        details.SetClosedLoop(session.ClosedLoop);
        details.SetEstimating(session.PayloadEstimator != null);
        if (view3D != null)
            ShowTask();
        int speed = 2;   // bulunamazsa 1×
        for (int k = 0; k < Speeds.Length; k++)
        {
            if (Speeds[k] == session.SpeedFactor)
                speed = k;
        }
        cmbSpeed.SelectedIndex = speed;
    }

    // Açık temada başlık dışındaki yazıların okunurluğu için hızlı görev çubuğunun yazı rengi.
    private void ApplyQuickBarColors()
    {
        lblQuick.ForeColor = Theme.Accent;
        lblStatus.ForeColor = Theme.Warn;
        quickBar.BackColor = Theme.Background;
        headerTools.BackColor = Color.Transparent;
    }
}
