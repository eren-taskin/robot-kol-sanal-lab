using System;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Web motorunun canlı girişleri için iki ek (WinForms çekirdeğinde yoktu; eski dosyalara yalnız "partial" ve iki alanın
/// "readonly"si kaldırılarak eklendi). Hesaplama değişmez: bir sonraki örnekte kullanılacak görevi ve tesisin temel
/// yükünü değiştirir. Yalnız koşuyu ilerleten iş parçacığından, iki örnek arasında çağrılmalıdır.
/// </summary>
public partial class ClosedLoopSimulator
{
    /// <summary>
    /// İzlenen görevi değiştirir (SetReference). Bir sonraki örnek yeni görevin referansını kullanır; kontrolcünün iç
    /// durumu (integral, süper-büküm terimi, yük kestirimi) sıfırlanmaz.
    /// </summary>
    public void ReplaceTask(IReferenceTask newTask)
    {
        ArgumentNullException.ThrowIfNull(newTask);
        task = newTask;
    }

    /// <summary>Tesisin temel yükü, kg (taşınan nesne hariç).</summary>
    public double BasePayloadKg { get { return initialPayloadKg; } }

    /// <summary>
    /// Tesisin temel yükünü hemen değiştirir (SetPayload). Görev o anda bir nesne taşıyorsa nesnenin kütlesi üstüne
    /// eklenir; Step her örnekte yükü yine "temel yük + taşınan nesne" yaptığı için değişiklik kalıcıdır. Kontrolcünün
    /// tahmini yükü değişmez.
    /// </summary>
    public void ChangeBasePayload(double massKg)
    {
        double carried = CarrySchedule != null && CarrySchedule.CarryingAt(Plant.TimeS) ? CarriedMassKg : 0.0;
        initialPayloadKg = massKg;
        Plant.ChangePayload(massKg + carried);
    }
}
