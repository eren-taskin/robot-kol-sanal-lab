using System.Collections.Generic;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Core.Session;

/// <summary>Oturumun reçel paketleme kısmı: kavanozların yakalanması, yerleri ve koli sayacı.</summary>
public partial class LabSession
{
    /// <summary>Reçel paketlemede hattın durumu (kavanozlar ve koli); diğer görevlerde null.</summary>
    public JamLine Jam { get; private set; }

    // Reset'te: görev reçel paketlemeyse hattı kurar; kaçırılan kavanoz kolu yüklemez.
    private void StartJam()
    {
        JamPackingTask jam = loop == null ? null : loop.Task as JamPackingTask;
        Jam = jam == null ? null : new JamLine(jam);
        if (Jam != null)
            loop.CarrySchedule = Jam;
    }

    // Advance'te: her kavanozun yakalanıp yakalanmadığına karar verir.
    private void UpdateJam(List<SimulationSample> fresh)
    {
        if (Jam != null)
            Jam.Update(fresh);
    }

    // Okumada: kavanozların yerleri ve koli sayacı.
    private void PlaceJars(LiveReadout r, Frame3 toolFrame)
    {
        if (Jam == null)
            return;
        r.Jars = Jam.JarBottoms(TimeS, toolFrame);
        r.BlockText = Jam.Describe(TimeS);
    }
}
