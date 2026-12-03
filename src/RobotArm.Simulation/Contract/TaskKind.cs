#nullable enable
namespace RobotArm.Simulation.Contract;

/// <summary>
/// Görev (eski Session.TaskKind ile aynı ad, üye ve sıra). Bilerek Contract ad alanındadır: kök ad alanında olsaydı
/// taşınan Collision kodundaki TaskKind adı eskisi yerine buna bağlanır ve derleme bozulurdu.
/// </summary>
public enum TaskKind
{
    /// <summary>0: eklem basamağı (web sürümünde var).</summary>
    JointStep,

    /// <summary>1: eklem uzayında beşinci derece yörünge (web sürümünde var).</summary>
    JointQuintic,

    /// <summary>2: Kartezyen hedef (web sürümünde var).</summary>
    Cartesian,

    /// <summary>3: çember izleme (web sürümünde henüz yok).</summary>
    Circle,

    /// <summary>4: A→B taşıma (web sürümünde var).</summary>
    PickPlace,

    /// <summary>5: şekil ve yazı çizme (web sürümünde henüz yok).</summary>
    Drawing,

    /// <summary>6: basket atışı (web sürümünde henüz yok).</summary>
    Basketball,

    /// <summary>7: kutuya bırakma (web sürümünde henüz yok).</summary>
    BoxDrop,

    /// <summary>8: engelden kaçınma (web sürümünde henüz yok).</summary>
    Obstacle,

    /// <summary>9: blokları üst üste yığma (web sürümünde henüz yok).</summary>
    Stack,

    /// <summary>10: reçel paketleme (web sürümünde henüz yok).</summary>
    JamPacking,

    /// <summary>11: restoran kapısı (web sürümünde henüz yok).</summary>
    Door,
}
