using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Reçel hattının durumu: her kavanoz için banttan yakalamanın sonucu (ConveyorCatch: kavrama anında uç kavanoza yeterince
/// yakın mı) ve kavanozların yerleri. Kavanoz dolum makinesinden çıkana dek görünmez, sonra bantta akar; yakalanırsa
/// tutucuyla taşınır ve kolideki bölmesinde kalır, kaçırılırsa bandın sonundan düşer. Görevin aşama bilgisini bu
/// sonuçlara göre düzeltir; tesisin yükü de buna göre değişir.
/// </summary>
public class JamLine : ITaskStatus
{
    private readonly JamPackingTask task;
    private readonly ConveyorCatch[] catches = new ConveyorCatch[JamPackingTask.Count];

    /// <summary>Görevi sarar.</summary>
    public JamLine(JamPackingTask task)
    {
        this.task = task;
        for (int k = 0; k < catches.Length; k++)
            catches[k] = new ConveyorCatch(task.Leg(k));
    }

    /// <summary>k. kavanozun yakalama sonucu.</summary>
    public ConveyorCatch Catch(int k) { return catches[k]; }

    /// <summary>Yeni örneklerle her kavanozun yakalanıp yakalanmadığına karar verir (her biri kendi kavrama anında).</summary>
    public void Update(List<SimulationSample> samples)
    {
        for (int k = 0; k < catches.Length; k++)
            catches[k].Update(samples);
    }

    /// <summary>t anında kolideki kavanoz sayısı.</summary>
    public int Packed(double t)
    {
        int n = 0;
        for (int k = 0; k < catches.Length; k++)
        {
            if (catches[k].Caught && !catches[k].CarryingAt(t) && t >= task.Leg(k).GraspStartS)
                n++;
        }
        return n;
    }

    /// <summary>Kaçırılan kavanoz sayısı.</summary>
    public int MissedCount()
    {
        int n = 0;
        for (int k = 0; k < catches.Length; k++)
        {
            if (catches[k].Missed)
                n++;
        }
        return n;
    }

    /// <summary>
    /// Kavanozların alt yüzlerinin ortaları, m (dolum makinesinin içindekiler null). tool: takım çerçevesi (tutucudaki
    /// kavanoz takım ekseni boyunca kavrama yüksekliği kadar aşağıdadır).
    /// </summary>
    public Point3[] JarBottoms(double t, Frame3 tool)
    {
        Point3[] jars = new Point3[catches.Length];
        for (int k = 0; k < catches.Length; k++)
        {
            ConveyorTask leg = task.Leg(k);
            if (catches[k].CarryingAt(t))
                jars[k] = tool.Apply(ConveyorTask.GraspZM, 0.0, 0.0);   // kapaktan tutulan kavanozun altı
            else if (t >= leg.GraspStartS && catches[k].Caught)
            {
                Point3 cell = JamPackingTask.Cell(k);
                jars[k] = new Point3(cell.X, cell.Y, JamPackingTask.CrateFloorM);
            }
            else
                jars[k] = leg.BlockY(t) > JamPackingTask.FillerY ? null : catches[k].BlockPositionAt(t);
        }
        return jars;
    }

    /// <summary>Koli ve kaçan kavanozlar sözle: "kolide 3/4 kavanoz · 1 kavanoz kaçtı".</summary>
    public string Describe(double t)
    {
        int missed = MissedCount();
        return "kolide " + Packed(t) + "/" + JamPackingTask.Count + " kavanoz" + (missed > 0 ? " · " + missed + " kavanoz kaçtı" : "");
    }

    /// <summary>Görev aşaması; çalışan kavanoz kaçırıldıysa "kaçırdı".</summary>
    public string PhaseAt(double t)
    {
        int k = task.LegAt(t);
        return catches[k].Missed && t >= task.Leg(k).GraspStartS && catches[k].CarryingAt(t) == false && task.Leg(k).CarryingAt(t)
            ? "kavanoz " + (k + 1) + "/" + JamPackingTask.Count + " · kaçırdı" : task.PhaseAt(t);
    }

    /// <summary>Tutucu açıklığı (görevin planı).</summary>
    public double GripperOpeningAt(double t) { return task.GripperOpeningAt(t); }

    /// <summary>Kavanoz tutucuda mı: yalnız o kavanoz yakalandıysa.</summary>
    public bool CarryingAt(double t) { return catches[task.LegAt(t)].CarryingAt(t); }

    /// <summary>Bu görevde kalem yoktur.</summary>
    public bool DrawingAt(double t) { return false; }

    /// <summary>Tek blok yoktur (kavanozlar JarBottoms ile yerleşir).</summary>
    public Point3 BlockPositionAt(double t) { return null; }

    /// <summary>Kolideki kavanozlar sözle.</summary>
    public string BlockPlaceAt(double t) { return Describe(t); }
}
