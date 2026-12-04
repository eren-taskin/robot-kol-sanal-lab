using RobotArm.Simulation.Model;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Web motorunun oturumdan istediği üç şey (WinForms çekirdeğinde yoktu; yeni dosya, eski dosyalara dokunulmadı):
/// kapalı çevrimde izlenen görev, görevi değiştirmek ve gerçek yükü koşu sırasında değiştirmek.
/// </summary>
public partial class LabSession
{
    /// <summary>Kapalı çevrimde izlenen görev; açık çevrimde null.</summary>
    public IReferenceTask ReferenceTask { get { return loop == null ? null : loop.Task; } }

    /// <summary>Kapalı çevrimde izlenen görevi değiştirir; açık çevrimde hiçbir şey yapmaz.</summary>
    public void ReplaceReferenceTask(IReferenceTask task)
    {
        if (loop != null)
            loop.ReplaceTask(task);
    }

    /// <summary>
    /// Gerçek yükü (taşınan nesne hariç) hemen değiştirir; ayarlardaki yük de güncellenir. Kontrolcünün tahmini yükü
    /// değişmez.
    /// </summary>
    public void ChangePayloadKg(double massKg)
    {
        Payload = new Payload(massKg);
        if (loop != null)
            loop.ChangeBasePayload(massKg);
        else
            simulator.ChangePayload(massKg);
    }

    /// <summary>
    /// Geçmişi kırpar: bu sınırı aşınca yalnız son iki örnek kalır. Çekirdek geçmişten yalnız son örneği okur (okuma,
    /// kestirim) ve başta en az iki örnek ister (IsAtStart); web'de geçmişi sayfa tutar. Fiziği etkilemez.
    /// </summary>
    public void TrimHistory(int keepBelow)
    {
        if (History.Count > keepBelow)
            History.RemoveRange(0, History.Count - 2);
    }
}
