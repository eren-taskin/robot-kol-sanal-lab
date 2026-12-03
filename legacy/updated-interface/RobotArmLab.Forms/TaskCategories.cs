using System.Drawing;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>
/// Görevlerin arayüzdeki kategorileri: temel hareketler, yol izleme ve çizim, taşıma ve yerleştirme, uygulama
/// senaryoları. Yalnız gösterim içindir; <see cref="TaskKind"/> değerleri ve sırası değişmez, kayıtlı ayarlar aynen okunur.
/// Görev sekmesindeki seçici (<see cref="TaskPicker"/>) ve hızlı çubuktaki kategori menüleri bu sınıfı kullanır.
/// Adlar Türkçedir; çeviriyi çağıran yapar (İngilizceleri LangText.Tasks.cs'tedir).
/// </summary>
public static class TaskCategories
{
    /// <summary>Kategori sayısı.</summary>
    public const int Count = 4;

    private static readonly TaskKind[][] Members =
    {
        new TaskKind[] { TaskKind.JointStep, TaskKind.JointQuintic, TaskKind.Cartesian },
        new TaskKind[] { TaskKind.Circle, TaskKind.Drawing },
        new TaskKind[] { TaskKind.PickPlace, TaskKind.BoxDrop, TaskKind.Obstacle, TaskKind.Stack },
        new TaskKind[] { TaskKind.JamPacking, TaskKind.Door, TaskKind.Basketball },
    };

    private static readonly string[] Names = { "Temel hareketler", "Yol izleme ve çizim", "Taşıma ve yerleştirme", "Uygulama senaryoları" };
    private static readonly string[] ShortNames = { "Temel", "Yol ve çizim", "Taşıma", "Uygulama" };
    private static readonly string[] Icons = { "◆", "✏", "▣", "✦" };

    /// <summary>Bir kategorideki en çok görev sayısı (seçici bu kadar kart kurar).</summary>
    public static int MaxTasks
    {
        get
        {
            int max = 0;
            foreach (TaskKind[] m in Members)
                max = System.Math.Max(max, m.Length);
            return max;
        }
    }

    /// <summary>Kategorinin görevleri, gösterim sırasıyla (kopya döner).</summary>
    public static TaskKind[] Tasks(int category)
    {
        return (TaskKind[])Members[category].Clone();
    }

    /// <summary>Görevin kategorisi; listede yoksa (yeni eklenmiş görev) 0.</summary>
    public static int Of(TaskKind kind)
    {
        for (int c = 0; c < Count; c++)
        {
            if (System.Array.IndexOf(Members[c], kind) >= 0)
                return c;
        }
        return 0;
    }

    /// <summary>Kategorinin başlıkta görünen tam adı (Türkçe).</summary>
    public static string Name(int category) { return Names[category]; }

    /// <summary>Kategorinin hap düğmelerdeki kısa adı (Türkçe).</summary>
    public static string ShortName(int category) { return ShortNames[category]; }

    /// <summary>Kategorinin simgesi (tek karakter).</summary>
    public static string Icon(int category) { return Icons[category]; }

    /// <summary>Kategorinin renk geçişi: temel mor→camgöbeği, çizim yeşil, taşıma sarı→turuncu, uygulama turuncu→pembe.</summary>
    public static Color[] Accent(int category)
    {
        switch (category)
        {
            case 1: return Theme.GoGradient;
            case 2: return Theme.PauseGradient;
            case 3: return Theme.HotGradient;
            default: return Theme.MainGradient;
        }
    }
}
