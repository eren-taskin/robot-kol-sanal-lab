using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>Görev kartlarının ve hızlı çubuk menülerinin kısa adları ve bir satırlık açıklamaları (Türkçe; İngilizceleri LangText.Tasks.cs'te).</summary>
public static partial class ScenarioTexts
{
    /// <summary>Görevin kartta ve menüde görünen kısa adı.</summary>
    public static string Title(TaskKind kind)
    {
        switch (kind)
        {
            case TaskKind.JointStep: return "Eklem basamağı";
            case TaskKind.JointQuintic: return "Beşinci derece yörünge";
            case TaskKind.Cartesian: return "Kartezyen hedef";
            case TaskKind.Circle: return "Çember izleme";
            case TaskKind.PickPlace: return "A→B taşıma";
            case TaskKind.Drawing: return "Şekil ve yazı çizimi";
            case TaskKind.Basketball: return "Basket atışı";
            case TaskKind.BoxDrop: return "Kutuya bırakma";
            case TaskKind.Obstacle: return "Engelden kaçınma";
            case TaskKind.Stack: return "Üst üste dizme";
            case TaskKind.JamPacking: return "Reçel paketleme";
            case TaskKind.Door: return "Restoran kapısı";
            default: return kind.ToString();
        }
    }

    /// <summary>Görevin bir satırlık açıklaması (kartın ikinci satırı, menüde ipucu).</summary>
    public static string Summary(TaskKind kind)
    {
        switch (kind)
        {
            case TaskKind.JointStep: return "Dört eklem aynı anda yeni açılara sıçrar.";
            case TaskKind.JointQuintic: return "Eklemler T sürede yumuşakça hedef açılara gider.";
            case TaskKind.Cartesian: return "Ters kinematikle uç verilen x, y, z noktasına gider.";
            case TaskKind.Circle: return "Uç, verilen merkezin çevresinde çember izler.";
            case TaskKind.PickPlace: return "Bloğu A'dan alıp B'ye bırakır, sonra geri getirir.";
            case TaskKind.Drawing: return "Kalemle kâğıda şekil, yazı ya da serbest çizim.";
            case TaskKind.Basketball: return "Topu kafasının üstünden potaya fırlatır.";
            case TaskKind.BoxDrop: return "Bloğu kaidenin üstündeki kutuya bırakır.";
            case TaskKind.Obstacle: return "Bloğu aradaki engelin üstünden aşırarak taşır.";
            case TaskKind.Stack: return "Üç bloğu sırayla üst üste koyup kule yapar.";
            case TaskKind.JamPacking: return "Banttaki dört kavanozu yakalayıp koliye dizer.";
            case TaskKind.Door: return "Zil çalınca kapıyı açar, tutar ve kapatır.";
            default: return "";
        }
    }
}
