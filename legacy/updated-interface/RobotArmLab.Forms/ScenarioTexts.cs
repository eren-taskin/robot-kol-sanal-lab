using RobotArmLab.Core.Session;

namespace RobotArmLab.Forms;

/// <summary>Görev sayfasının üstündeki açıklama metinleri, göreve göre (İngilizceleri LangText.Notes'ta).</summary>
public static partial class ScenarioTexts
{
    /// <summary>Seçilen görevin açıklaması (Türkçe; çeviriyi çağıran yapar).</summary>
    public static string Info(TaskKind kind)
    {
        bool box = kind == TaskKind.BoxDrop, obstacle = kind == TaskKind.Obstacle, basket = kind == TaskKind.Basketball;
        bool stack = kind == TaskKind.Stack;
        bool pick = kind == TaskKind.PickPlace;
        return kind == TaskKind.Door
            ? "Kol kapının içinde bekler. Müşteri zile basınca tutamağı kavrar, kapıyı 90° açar, müşteriler geçene dek açık "
                + "tutar, sonra kapatır. Kapı gerçek bir cisimdir: kapatıcı yayı ve menteşe sürtünmesi kola tepki kuvveti uygular."
            : kind == TaskKind.JamPacking
            ? "Reçel imalathanesi: dört kavanoz bantta sırayla akar. Kol her birine yetişip hızını eşler, kapağından kavrar "
                + "ve kolinin 2×2 bölmelerine yerleştirir; parmaklar koli duvarlarının üstünde kalır. Kaçan kavanoz banttan düşer."
            : stack
            ? "Üç blok 1, 2, 3 alanlarından alınıp K'de üst üste konur; blok alttakinden 12,5 mm'den fazla kayarsa kule devrilir. "
                + "CT, PID ve PD+G dürtmeyi düzeltir; STSMC ile otomatik dürtme 15,88 s'de olursa 2. blok kayar, kule devrilir."
            : obstacle
            ? "Kol bloğu A'dan B'ye taşır; arada bir engel vardır. Kaçınma açıksa tutucuyu 45° eğip bloğu engelin "
                + "üstünden aşırır; kapalıysa düz taşır ve çarpar (durum etiketi kırmızı: ÇARPIŞMA)."
            : box
            ? "Kol bloğu A'dan alır (yerini aşağıda değiştirin), tutucuyu 45° eğerek kutunun tam üstüne getirir, dikey iner "
                + "ve ağzın 1 cm üstünden bırakır. Blok fizikle düşer. Kolun erişemediği yerlerde görev başlamaz, nedeni yazar."
            : basket
            ? "Kol topu kafasının üstünden potaya fırlatır; top bırakılınca gerçek uç hızıyla uçar, çembere ve panoya "
                + "çarpıp sekebilir. CT, STSMC ve FF-STSMC sayı yapar, PID ve PD+G savurmada geri kalır."
            : pick
            ? "Kol bloğu A'dan alıp B'ye (17 cm, −40°) bırakır, sonra geri getirir. A'nın yerini aşağıda değiştirin; kol "
                + "bloğa erişemiyorsa görev başlamaz ve nedeni yazar (sahnede erişim halkası çizilir)."
            : "Kol, tutucusundaki kalemle masadaki kâğıda çizer. Harfler, rakamlar, boşluk ve - yazılabilir; Türkçe "
                + "harfler noktasız çizilir (Ü → U).";
    }
}
