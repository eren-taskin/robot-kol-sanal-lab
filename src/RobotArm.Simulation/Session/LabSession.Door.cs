using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>Restoran kapısı görevine arayüzden erişim: zil düğmesi, kapı ve müşteriler.</summary>
public partial class LabSession
{
    /// <summary>Kapı görevi seçilip kurulduysa görev nesnesi (kapı ve müşterilerle); yoksa null.</summary>
    public DoorTask DoorTask
    {
        get { return loop == null ? null : loop.Task as DoorTask; }
    }

    /// <summary>
    /// Zile basar (arayüzdeki düğme). Kapı görevinde ve kol beklerken kabul edilir; zil bir sonraki çözücü adımında
    /// işlenir. Kabul edilmezse (görev başka, kol kapıyla meşgul, koşu bitti) false döner.
    /// </summary>
    public bool PressDoorButton()
    {
        DoorTask door = DoorTask;
        return door != null && CanContinue && door.Press(TimeS);
    }
}
