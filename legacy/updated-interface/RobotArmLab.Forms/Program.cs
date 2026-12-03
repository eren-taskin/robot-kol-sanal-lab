using System;
using System.Windows.Forms;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// Uygulamanın giriş noktası: tercihleri (dil, tema) yükler ve ana pencereyi açar. Kullanıcı dili veya temayı
/// değiştirince pencere kapanır ve aynı simülasyon oturumuyla (ayarlar ve geçmiş korunarak) yeniden kurulur; böylece
/// her denetim yeni renklerle ve yeni dille oluşur.
/// </summary>
internal static class Program
{
    /// <summary>
    /// [STAThread]: Windows Forms ve WPF (3B görünüm) tek iş parçacıklı "apartman" ister; yoksa ElementHost çalışmaz.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();   // yüksek DPI ve görsel stiller (proje dosyasındaki ayarlardan üretilir)
        UiSettings settings = UiSettings.Load();
        LabSession session = new LabSession();
        bool again = true;
        while (again)
        {
            settings.Apply();
            MainForm form = new MainForm(session, settings);
            Application.Run(form);
            again = form.RestartRequested;
        }
    }
}
