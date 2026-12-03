using System.Collections.Generic;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests.Experiments;

/// <summary>Koşu boyunca görevin ara durumları: bloğun gördüğü yerler ve kalemin kâğıda değip değmediği.</summary>
public class TaskTrace
{
    /// <summary>Bloğun yeri sözle, koşu boyunca görülen bütün değerler.</summary>
    public HashSet<string> Places = new HashSet<string>();

    /// <summary>A→B taşımada blok B'ye konduktan sonra A'ya da döndü mü.</summary>
    public bool BackToA;

    /// <summary>Kalem kâğıda değdi mi.</summary>
    public bool Drew;

    /// <summary>Şu anın durumunu ekler.</summary>
    public void Observe(LabSession s)
    {
        ITaskStatus st = s.TaskStatus;
        if (st == null)
            return;
        string place = st.BlockPlaceAt(s.TimeS);
        if (place == "masada, A alanında" && Places.Contains("masada, B alanında"))
            BackToA = true;
        Places.Add(place);
        Drew |= st.DrawingAt(s.TimeS);
    }
}

/// <summary>Görev tamamlandı mı (RAL.IT.29'daki ölçütlerle): göreve özgü sonuç ve sözle anlatımı.</summary>
public static class TaskOutcome
{
    /// <summary>Görev tamamlandıysa true; outcome sonucu sözle verir.</summary>
    public static bool Completed(LabSession s, TaskTrace trace, out string outcome)
    {
        switch (s.Closed.Task)
        {
            case TaskKind.PickPlace:
                outcome = trace.BackToA ? "B'ye gitti, A'ya döndü" : trace.Places.Contains("masada, B alanında") ? "yalnız B'ye gitti" : "B'ye ulaşmadı";
                return trace.BackToA;
            case TaskKind.Obstacle:
                outcome = s.TaskStatus.BlockPlaceAt(s.TimeS);
                return outcome == "masada, B alanında";
            case TaskKind.BoxDrop:
                outcome = s.Dropped.Released ? s.Dropped.Describe() : "bırakılmadı";
                return s.Dropped.Settled && s.Dropped.InBox;
            case TaskKind.Stack:
                outcome = s.Stack.Describe();
                return s.Stack.Stacked == StackPlan.Count && s.Stack.ToppledBlock == 0;
            case TaskKind.Drawing:
                outcome = trace.Drew ? s.TaskStatus.PhaseAt(s.TimeS) : "kalem kâğıda değmedi";
                return trace.Drew && outcome == "bitti";
            case TaskKind.Basketball:
                outcome = s.Ball.Describe();
                return s.Ball.Scored;
            case TaskKind.JamPacking:
                outcome = s.Jam.Describe(s.TimeS);
                return s.Jam.Packed(s.TimeS) == JamPackingTask.Count && s.Jam.MissedCount() == 0;
            case TaskKind.Door:
                outcome = s.DoorTask.CompletedCycles + " döngü";
                return s.DoorTask.CompletedCycles >= 1;
            default:
                outcome = "";   // hareket görevlerinde sonuç durmamaktır
                return true;
        }
    }
}
