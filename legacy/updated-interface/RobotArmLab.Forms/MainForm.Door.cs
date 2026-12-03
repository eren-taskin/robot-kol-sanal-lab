using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// Restoran kapısı görevinin hızlı çubuk düğmesi: görev Uygulama menüsünden başlatılır, "Zile bas" müşterinin zile
/// basmasıdır (kol beklerken kabul edilir, yeni bir aç-tut-kapat döngüsü başlatır). Zil Core'da işlenir; burası
/// yalnız düğmeyi oturuma iletir ve sonucu çubukta yazar.
/// </summary>
public partial class MainForm
{
    /// <summary>Zile elle basılacaksa birkaç aç-tut-kapat döngüsüne yeten koşu süresi, s.</summary>
    public const double ManualDoorRunS = 60.0;

    private const int BellButtonWidth = 118;    // "Zile bas" düğmesinin genişliği, piksel

    // Zil düğmesini hızlı çubuğa, durum yazısının önüne ekler (kapı görevi Uygulama menüsündedir).
    private void AddDoorButtons()
    {
        AddQuickButton("◉  " + Lang.T("Zile bas"), Theme.HotGradient, BellButtonWidth, delegate { RingBell(); });
    }

    // Zile basar; kabul edilirse duraklatılmış koşuyu sürdürür.
    private void RingBell()
    {
        if (session.DoorTask == null)
        {
            lblStatus.Text = Lang.T("Zil yalnız kapı görevinde çalışır: önce Uygulama menüsünden Restoran kapısını başlatın.");
            return;
        }
        if (!session.PressDoorButton())
        {
            lblStatus.Text = Lang.T("Zil şimdi sayılmadı: kol bir döngüdeyken ya da koşu bitmişken yeni basış kabul edilmez.");
            return;
        }
        lblStatus.Text = Lang.T("Zil çaldı: kol kapıyı açmaya gidiyor.");
        if (!timer.Enabled)
        {
            clock.Restart();
            timer.Start();
        }
    }
}
