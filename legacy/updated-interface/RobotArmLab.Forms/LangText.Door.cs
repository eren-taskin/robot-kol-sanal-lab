namespace RobotArmLab.Forms;

/// <summary>
/// Restoran kapısı görevinin metinlerinin İngilizcesi: görev adı, aşamalar, düğmeler, Görev sekmesi satırları, çubuk
/// iletileri, açıklama, Core'un hata iletileri ve nesne kutusundaki bileşik metnin ("kapı 89° açık · müşteri 1/2
/// içeride") parçaları.
/// </summary>
public static partial class LangText
{
    private static readonly string[] Door =
    {
        "Restoran kapısı (aç, tut, kapat)", "Restaurant door (open, hold, close)",
        "kapının yanına geçiyor", "moving beside the door", "müşteri bekliyor", "waiting for a customer",
        "tutamağa uzanıyor", "reaching for the handle", "tutamağa yaklaşıyor", "approaching the handle",
        "tutamağı kavrıyor", "grasping the handle", "kapıyı açıyor", "opening the door",
        "kapıyı açık tutuyor", "holding the door open", "kapıyı kapatıyor", "closing the door",
        "tutamağı bırakıyor", "releasing the handle", "bekleme yerine dönüyor", "returning to standby",
        "kapı kapalı", "door closed", "tutamak tutucudan kaydı!", "handle slipped from the gripper!",
        "Kapı", "Door", "Zile bas", "Ring bell", "Müşteri sayısı:", "Customers:", "Zil anı (s):", "Bell time (s):",
        "Zile ben basacağım (otomatik zil yok)", "I will ring the bell (no automatic bell)",
        "Zil yalnız kapı görevinde çalışır: önce Uygulama menüsünden Restoran kapısını başlatın.", "The bell only works in the door task: start Restaurant door from the Scenarios menu first.",
        "Zil şimdi sayılmadı: kol bir döngüdeyken ya da koşu bitmişken yeni basış kabul edilmez.",
        "Bell ignored: a new press is not accepted during a cycle or after the run has ended.",
        "Zil çaldı: kol kapıyı açmaya gidiyor.", "Bell rang: the arm is going to open the door.",
        " (bir aç-tut-kapat döngüsü)", " (one open-hold-close cycle)",
        " Zile siz basacaksınız: hızlı çubuktan başlatınca koşu süresi 60 s olur.", " You will ring the bell: starting it from the quick bar sets the run time to 60 s.",
        "Nesne (blok / top / kapı)", "Object (block / ball / door)", "RESTORAN", "RESTAURANT",
        "Kol kapının içinde bekler. Müşteri zile basınca tutamağı kavrar, kapıyı 90° açar, müşteriler geçene dek açık tutar, sonra kapatır. Kapı gerçek bir cisimdir: kapatıcı yayı ve menteşe sürtünmesi kola tepki kuvveti uygular.",
        "The arm waits inside the door. When a customer rings the bell it grasps the handle, opens the door to 90°, holds it until the customers have passed, then closes it. The door is a real body: the closer spring and hinge friction push back on the arm.",
        "Kapı görevi sabit adımlı bir çözücü ister (Euler, Heun veya RK4): kapı her adımda kolla eşlenir.",
        "The door task needs a fixed-step solver (Euler, Heun or RK4): the door is coupled to the arm at every step.",
        "Zil anı bir sayı olmalıdır (negatif: yalnız düğmeyle).", "The bell time must be a number (negative: button only).",
        "Kapının yanındaki bekleme noktasına erişilemiyor.", "The standby point beside the door cannot be reached.",
    };

    // Bileşik metinlerin parçaları; genel parçalardan önce uygulanır (uzundan kısaya).
    private static readonly string[] DoorFragments =
    {
        "Kapı tutamağının yayı ", "The door handle's arc at ", "° açıda erişim alanının veya eklem sınırlarının dışında.",
        "° is outside the reach or joint limits.", "Müşteri sayısı 1 ile ", "The number of customers must be between 1 and ",
        "° açık", "° open", "kapı ", "door ", " içeride", " inside", "müşteri ", "customers ",
    };
}
