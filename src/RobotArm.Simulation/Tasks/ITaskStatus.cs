using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Görevin o anki aşamasını anlatan görevlerin arayüzü (al-bırak, şekil ve yazı çizme). Arayüz ve 3B görünüm
/// durum etiketini, tutucunun açıklığını, bloğun yerini ve kalemin kâğıtta olup olmadığını buradan okur.
/// </summary>
public interface ITaskStatus
{
    /// <summary>t (s) anındaki görev aşamasının Türkçe adı (ör. "uzanıyor", "kavrıyor", "taşıyor").</summary>
    string PhaseAt(double t);

    /// <summary>Tutucunun açıklığı: 0 kapalı, 1 tam açık.</summary>
    double GripperOpeningAt(double t);

    /// <summary>Blok bu anda tutucuda mı (tesisin yükü buna göre değişir).</summary>
    bool CarryingAt(double t);

    /// <summary>Kalem bu anda kâğıtta mı (çizilen iz yalnız bu sırada kalır).</summary>
    bool DrawingAt(double t);

    /// <summary>Bloğun masadaki yeri (alt yüzünün ortası, m); görevde blok yoksa null. Taşınırken son bırakıldığı yer.</summary>
    Point3 BlockPositionAt(double t);

    /// <summary>Bloğun yeri sözle: "tutucuda", "masada, A alanında" ...; görevde blok yoksa boş metin.</summary>
    string BlockPlaceAt(double t);
}
