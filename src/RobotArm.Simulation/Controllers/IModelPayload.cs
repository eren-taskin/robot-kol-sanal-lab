using RobotArm.Simulation.Dynamics;

namespace RobotArm.Simulation.Controllers;

/// <summary>
/// Kendi dinamik modeline tahmini yük yazılan kontrolcüler (CT, STSMC, FF-STSMC, PD+G). Yalnız "Görevden yük bilgisi
/// (yalnız test)" ayarı açıkken kullanılır: kavrama ve bırakma anında simülatör modeli yeni yükle değiştirir. Kontrol
/// yasası değişmez. Yükü kendisi kestiren PS-STSMC bu arayüzü uygulamaz; onun kestirimine dokunulmaz.
/// </summary>
public interface IModelPayload
{
    /// <summary>Kontrolcünün modelini verilen modelle değiştirir (iç durum korunur).</summary>
    void ReplaceModel(ArmDynamics model);
}
