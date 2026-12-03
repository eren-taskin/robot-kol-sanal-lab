using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Ana pencere. Yalnız bağlantı (wiring) yapar: kontrollerdeki değerleri LabSession'a yazar, düğmelere basılınca
/// oturumun metotlarını çağırır ve sonuçları çizer. Fizik, çözücü, zamanlama, görev aşamaları ve canlı okumalar
/// LabSession'dadır.
/// </summary>
public partial class MainForm : Form
{
    private static readonly double[] Speeds = { 0.25, 0.5, 1.0, 2.0, 4.0 };   // cmbSpeed sırasıyla
    private const long PlotRefreshMs = 100;   // grafikler en çok 100 ms'de bir yeniden çizilir (çizim pahalıdır)

    private readonly LabSession session;   // simülasyon oturumu; dil veya tema değişince yeni pencereye aktarılır
    private readonly UiSettings ui;        // dil ve tema tercihleri
    private readonly Stopwatch clock = new Stopwatch();         // iki zamanlayıcı tıkı arasında geçen gerçek süre
    private readonly Stopwatch plotClock = Stopwatch.StartNew(); // son grafik çiziminden beri geçen süre
    private readonly ToolTrail trail = new ToolTrail();   // uç izi ve mürekkep (Core hesaplar, 3B görünüm çizer)
    private readonly PlotData plotData = new PlotData();
    private ScopePanel scopes;
    private DetailPlots details;
    private ComparePanel comparePanel;
    private ArmView3D view3D;   // 3B görünüm açılamadıysa null
    private string viewNote = "";   // 3B görünüm açılamadıysa nedeni (araç çubuğunda gösterilir)

    /// <summary>Tasarımcı için: yeni bir oturum ve varsayılan tercihlerle pencereyi kurar.</summary>
    public MainForm() : this(new LabSession(), new UiSettings())
    {
    }

    /// <summary>
    /// Pencereyi verilen oturum ve tercihlerle kurar: çalışma anında eklenen görünümleri oluşturur, temayı ve dili
    /// uygular, kontrolleri oturumdan doldurur ve (dil/tema değişikliğinden sonra) önceki koşuyu geri getirir.
    /// </summary>
    public MainForm(LabSession session, UiSettings ui)
    {
        this.session = session;
        this.ui = ui;
        InitializeComponent();
        CreateRuntimeViews();
        AddPreferenceButtons();
        Lang.Translate(this);
        DarkStyle.Apply(this);
        ApplyQuickBarColors();
        Icon = GradientHeader.LoadIcon() ?? Icon;   // sol üstteki ve görev çubuğundaki simge
        LoadControlsFromSession();
        RestoreRun();
        ShowState(true);
    }

    // Oturumdaki ayarları sekmelerdeki kontrollere yazar. PropertyGrid parametre nesnesini doğrudan düzenler.
    private void LoadControlsFromSession()
    {
        propertyGrid.SelectedObject = session.Parameters;
        environmentPanel.LoadFrom(session);
        solverPanel.LoadFrom(session);
        inputPanel.LoadFrom(session);
        controlPanel.LoadFrom(session);
        taskPanel.LoadFrom(session);
        chkGravity.Checked = session.GravityFeedForward;
    }

    // Bütün sekmelerdeki değerleri oturuma yazar ve oturumu döndürür (Karşılaştır paneli de bunu çağırır).
    private LabSession ApplyControlsToSession()
    {
        environmentPanel.ApplyTo(session);
        solverPanel.ApplyTo(session);
        inputPanel.ApplyTo(session);
        controlPanel.ApplyTo(session);
        taskPanel.ApplyTo(session);
        session.Closed.GravityFeedForward = chkGravity.Checked;
        return session;
    }

    // Kontrollerdeki değerleri oturuma yazar ve simülasyonu baştan kurar. Ayar hatalıysa hataları gösterir.
    private bool ResetFromControls()
    {
        ApplyControlsToSession();
        List<string> errors = session.Reset();
        if (errors.Count > 0)
        {
            ShowProblem(errors);
            return false;
        }
        HideProblem();
        plotData.Parameters = session.Parameters;
        scopes.SetClosedLoop(session.ClosedLoop);
        details.SetClosedLoop(session.ClosedLoop);
        details.SetEstimating(session.PayloadEstimator != null);
        plotData.Clear();
        plotData.Append(session.History);
        trail.Clear();
        if (view3D != null)
            ShowTask();
        ShowState(true);
        return true;
    }

    // Başlat: koşu yeni başlıyorsa veya bitmişse önce ayarlar uygulanır; duraklatılmış koşu kaldığı yerden sürer.
    private void btnStart_Click(object sender, EventArgs e)
    {
        if (session.IsAtStart || !session.CanContinue)
        {
            if (!ResetFromControls())
                return;
        }
        clock.Restart();
        timer.Start();
    }

    private void btnPause_Click(object sender, EventArgs e)
    {
        timer.Stop();
    }

    private void btnReset_Click(object sender, EventArgs e)
    {
        timer.Stop();
        ResetFromControls();
    }

    // Zamanlayıcı tıkı: geçen gerçek süre kadar simülasyon ilerletilir, yeni örnekler grafiğe eklenir, ekran yenilenir.
    // Bir while döngüsü kullanılmaz: döngü pencerenin mesaj kuyruğunu kilitler, düğmeler ve çizim donardı.
    private void timer_Tick(object sender, EventArgs e)
    {
        double wallSeconds = clock.Elapsed.TotalSeconds;
        clock.Restart();
        List<SimulationSample> fresh = session.Advance(wallSeconds);
        plotData.Append(fresh);
        trail.PathEnabled = ToolTrail.ShowsPath(session);   // çizimde yalnız mürekkep
        trail.Append(fresh, session.TaskStatus);
        PresentationTick();
        if (!session.CanContinue)
            timer.Stop();
        ShowState(!session.CanContinue);
    }

    // Kolun pozunu görünümlere, okumaları alttaki şeride, durumu etikete ve araç çubuğuna yazar. Grafikler en çok
    // 100 ms'de bir (ya da force ise hemen) yeniden çizilir.
    private void ShowState(bool force)
    {
        LiveReadout r = session.Readout();
        double payloadKg = session.History[session.History.Count - 1].PayloadKg;   // al-bırakta koşu sırasında değişir
        armView2D.SetPose(session.CurrentJointPositions(), session.CurrentQRad()[0], payloadKg);
        if (view3D != null)
        {
            view3D.SetPose(session.CurrentLinkFrames(), r, payloadKg);
            view3D.SetTrail(trail);
        }
        statusChip.Set(r.Status, Lang.Phrase(r.StatusText));
        readoutPanel.Show(r);
        if (force || plotClock.ElapsedMilliseconds >= PlotRefreshMs)
        {
            plotClock.Restart();
            scopes.RefreshAll();
            details.RefreshVisible(detailPages);
        }
        lblSimTime.Text = "t = " + session.TimeS.ToString("0.000", CultureInfo.CurrentCulture) + " s";
        lblStatus.Text = session.StatusMessage.Length > 0 ? Lang.Phrase(session.StatusMessage) : viewNote;
    }

    // Yerçekimi ileri beslemesi koşu sırasında hemen uygulanır; Sıfırla gerekmez.
    private void chkGravity_CheckedChanged(object sender, EventArgs e)
    {
        session.GravityFeedForward = chkGravity.Checked;
        ShowState(false);
    }

    // Hız değişikliği hemen uygulanır; Sıfırla gerekmez.
    private void cmbSpeed_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (cmbSpeed.SelectedIndex >= 0)
            session.SpeedFactor = Speeds[cmbSpeed.SelectedIndex];
    }

    private void btnDefaults_Click(object sender, EventArgs e)
    {
        session.Parameters = ArmParameters.Default();
        propertyGrid.SelectedObject = session.Parameters;
    }

    private void btnSaveCsv_Click(object sender, EventArgs e)
    {
        if (saveCsvDialog.ShowDialog(this) != DialogResult.OK)
            return;
        try
        {
            session.SaveCsv(saveCsvDialog.FileName);
        }
        catch (IOException ex)
        {
            MessageBox.Show(this, Lang.T("Dosya yazılamadı: ") + ex.Message, Lang.T("CSV kaydet"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (UnauthorizedAccessException ex)
        {
            MessageBox.Show(this, Lang.T("Bu klasöre yazma izni yok: ") + ex.Message, Lang.T("CSV kaydet"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        timer.Stop();
    }
}
