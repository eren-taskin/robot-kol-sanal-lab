namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Kapı görevinin 3B çizimi için sahne ölçüleri (fizikte rol oynamaz): vitrin duvarı, kapı panelinin ve tutamağın
/// kalınlıkları, zil düğmesi ve müşteri figürleri. Arayüz yalnız bu sabitleri, <see cref="SwingDoor"/>'u ve
/// <see cref="CustomerGroup"/>'u kullanır; kendi sayısını uydurmaz. Ölçek 1:10'dur (0,21 m'lik kapı gerçekte 2,1 m).
/// </summary>
public static class DoorScene
{
    /// <summary>Duvarın kalınlığı, m. İç yüzü y = HingeY doğrusundadır, duvar dışa (+y) doğru kalınlaşır.</summary>
    public const double WallThicknessM = 0.008;

    /// <summary>Duvarın yüksekliği, m: 0,21 m'lik kapı ve üstünde 0,04 m'lik kasa.</summary>
    public const double WallHeightM = 0.25;

    /// <summary>Duvarın x boyunca başı, m (kol tabanının biraz arkası).</summary>
    public const double WallMinX = -0.05;

    /// <summary>Duvarın x boyunca sonu, m (kapının sağında zil ve vitrin için yer kalır).</summary>
    public const double WallMaxX = 0.50;

    /// <summary>Kapı panelinin kalınlığı, m. İç yüzü menteşe doğrusundadır; panel dışa doğru kalınlaşır.</summary>
    public const double PanelThicknessM = 0.005;

    /// <summary>Dik tutamak çubuğunun çapı, m (tutucunun parmakları arasına sığar).</summary>
    public const double HandleDiameterM = 0.008;

    /// <summary>Zil düğmesinin ortasının x'i, m: kapının dışarıdan sağında.</summary>
    public const double ButtonX = SwingDoor.HingeX + SwingDoor.WidthM + 0.03;

    /// <summary>Zil düğmesinin ortasının y'si, m: duvarın dış yüzü.</summary>
    public const double ButtonY = SwingDoor.HingeY + WallThicknessM;

    /// <summary>Zil düğmesinin yüksekliği, m (gerçekte ≈ 0,9 m).</summary>
    public const double ButtonZ = 0.09;

    /// <summary>Zil düğmesinin yarıçapı, m.</summary>
    public const double ButtonRadiusM = 0.007;

    /// <summary>Müşteri figürünün gövde (silindir) yüksekliği, m; başla birlikte figür ≈ 0,17 m (gerçekte 1,7 m).</summary>
    public const double CustomerBodyHeightM = 0.14;

    /// <summary>Müşteri figürünün baş (küre) yarıçapı, m.</summary>
    public const double CustomerHeadRadiusM = 0.012;
}
