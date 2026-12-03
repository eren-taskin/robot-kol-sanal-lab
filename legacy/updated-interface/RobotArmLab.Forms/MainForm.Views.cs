using System;
using System.Collections.Generic;
using System.Windows.Forms;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Forms;

/// <summary>
/// Ana pencerenin çalışma anında kurulan görünümleri: ayar sayfaları, eşzamanlı grafikler, ayrıntı sayfaları,
/// karşılaştırma paneli, 3B sahne ve görevin sabit çizimleri (MainForm.cs 250 satırı aşmasın diye ayrı dosyadadır).
/// </summary>
public partial class MainForm
{
    // Grafikler ve 3B görünüm tasarımcıda değil burada eklenir: tasarımcı bu kütüphaneleri yüklemek zorunda kalmaz
    // ve 3B görünüm açılamazsa (ör. eksik WPF bileşeni) yerine 2B görünüm konur, program çalışmaya devam eder.
    private void CreateRuntimeViews()
    {
        AddSettingsPages();
        AddScenarioButtons();
        AddTaskMenus();
        AddPushButton();
        AddDoorButtons();
        AddPresentation();
        AddProblemBanner();
        scopes = new ScopePanel(plotData);
        scopes.Dock = DockStyle.Fill;
        scopeHost.Controls.Add(scopes);
        detailPages.AddPage("Sistem hakkında", aboutPanel);
        detailPages.AddPage("Yan görünüm (2B)", armView2D);
        details = new DetailPlots(plotData, detailPages);
        comparePanel = new ComparePanel();
        comparePanel.PrepareSession = ApplyControlsToSession;
        detailPages.AddPage("Karşılaştır", comparePanel);
        detailPages.SelectedChanged += delegate { details.RefreshVisible(detailPages); };
        try
        {
            view3D = new ArmView3D(session.Parameters);
            view3D.Dock = DockStyle.Fill;
            view3DHost.Controls.Add(view3D);
            if (!view3D.UsesMeshes)
                viewNote = Lang.T("Parça modelleri (Assets) bulunamadı; kol kutu ve silindirlerle çiziliyor.");
        }
        catch (Exception ex)
        {
            view3D = null;
            detailPages.RemovePage(armView2D);
            view3DHost.Controls.Add(armView2D);   // 3B yerine 2B yan görünüm
            viewNote = Lang.T("3B görünüm açılamadı, yalnız 2B görünüm kullanılıyor: ") + ex.Message;
        }
    }

    // Soldaki ayar kartının altı sayfası.
    private void AddSettingsPages()
    {
        settingsPages.AddPage("Kol", pageParameters);
        settingsPages.AddPage("Ortam ve yük", environmentPanel);
        settingsPages.AddPage("Çözücü", solverPanel);
        settingsPages.AddPage("Giriş", inputPanel);
        settingsPages.AddPage("Kontrol", controlPanel);
        settingsPages.AddPage("Görev", taskPanel);
    }

    // Görevin sabit çizimleri: açık çevrimde hiçbiri, kapalı çevrimde alanlar, kılavuz çizgiler, hedef ve pota.
    private void ShowTask()
    {
        bool closed = session.ClosedLoop;
        view3D.SetTask(closed ? TaskGeometry.Spots(session.Closed) : new Point3[0], TaskGeometry.SpotNames(session.Closed),
            closed ? TaskGeometry.Guides(session.Closed) : new List<List<Point3>>(),
            closed ? TaskGeometry.Path(session.Closed, session.Parameters) : new List<Point3>(),
            closed ? TaskGeometry.Hoop(session.Closed) : null,
            closed ? TaskGeometry.DropBox(session.Closed) : null,
            closed && session.Closed.Task == TaskKind.Obstacle ? ObstaclePlan.Box(session.Closed.ObstacleHeightM) : null);
        view3D.SetBelt(closed ? TaskGeometry.BeltStartY(session.Closed) : double.NaN, session.Closed.BeltSpeedMps);
        view3D.SetJamLine(closed && session.Closed.Task == TaskKind.JamPacking);
        view3D.SetDoorScene(closed && session.Closed.Task == TaskKind.Door);
    }
}
