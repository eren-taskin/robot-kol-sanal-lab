using System;
using System.Collections.Generic;
using System.Windows.Forms;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// Sunum modu: hazır senaryonun (Core'daki PresentationScript) adımlarını sırayla koşturur. Her adım kurulur ve başlar;
/// koşu sırasındaki olaylar (yerçekimi ileri beslemesini kapat/aç, kola dürt) zamanı gelince uygulanır; adım bitince
/// 3 s sonra sıradaki adıma geçilir. Şerit (PresentationBanner) başlığı, açıklamayı ve düğmeleri gösterir.
/// </summary>
public partial class MainForm
{
    private const int AutoNextMs = 3000;   // adım bitince sıradakine geçmeden önceki bekleme

    private readonly PresentationBanner banner = new PresentationBanner();
    private readonly Timer nextTimer = new Timer();
    private List<PresentationStep> steps;
    private PresentationRunner runner;
    private int stepIndex = -1;

    // Sunum düğmesini ve şeridi kurar.
    private void AddPresentation()
    {
        PillButton start = AddQuickButton("🎬  " + Lang.T("Sunum modu"), Theme.HotGradient, 150, delegate { StartPresentation(); });
        quickBar.Controls.SetChildIndex(start, 0);   // çubuğun en başına
        banner.Dock = DockStyle.Top;
        cardScene.Controls.Add(banner);   // son eklenen en önce yerleşir: şerit kartın en üstünde, durum etiketinin üstünde
        banner.PreviousClicked += delegate { ShowPresentationStep(Math.Max(0, stepIndex - 1)); };
        banner.NextClicked += delegate { NextPresentationStep(); };
        banner.StopClicked += delegate { StopPresentation(); };
        nextTimer.Interval = AutoNextMs;
        nextTimer.Tick += delegate { nextTimer.Stop(); NextPresentationStep(); };
    }

    private void StartPresentation()
    {
        steps = PresentationScript.Default();
        ShowPresentationStep(0);
    }

    private void NextPresentationStep()
    {
        if (steps == null)
            return;
        if (stepIndex + 1 >= steps.Count)
            StopPresentation();
        else
            ShowPresentationStep(stepIndex + 1);
    }

    // Adımı kurar ve başlatır.
    private void ShowPresentationStep(int k)
    {
        nextTimer.Stop();
        timer.Stop();
        stepIndex = k;
        ApplyControlsToSession();
        steps[k].ApplyTo(session);
        LoadControlsFromSession();
        RestoreRun();
        banner.ShowStep(k, steps.Count, Lang.T(steps[k].Title), Lang.T(steps[k].Caption));
        runner = new PresentationRunner(steps[k]);
        if (ResetFromControls())
            btnStart_Click(null, EventArgs.Empty);
    }

    private void StopPresentation()
    {
        nextTimer.Stop();
        steps = null;
        runner = null;
        stepIndex = -1;
        banner.Visible = false;
    }

    // Zamanlayıcı tıkında çağrılır: adımın olaylarını uygular; koşu bittiyse sıradaki adımı zamanlar.
    private void PresentationTick()
    {
        if (runner == null)
            return;
        if (runner.ApplyDue(session) > 0)
            chkGravity.Checked = session.GravityFeedForward;   // anahtar ekranda da değişsin
        if (!session.CanContinue && !nextTimer.Enabled)
            nextTimer.Start();
    }
}
