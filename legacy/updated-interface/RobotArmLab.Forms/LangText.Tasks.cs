namespace RobotArmLab.Forms;

/// <summary>Görev kategorilerinin, görev kartlarının ve hızlı çubuk menülerinin İngilizceleri.</summary>
public static partial class LangText
{
    private static readonly string[] Tasks =
    {
        // Kategoriler: tam ad (başlık) ve kısa ad (hap, menü düğmesi)
        "Temel hareketler", "Basic motions", "Yol izleme ve çizim", "Path tracking and drawing",
        "Taşıma ve yerleştirme", "Handling and placing", "Uygulama senaryoları", "Application scenarios",
        "Temel", "Basic", "Yol ve çizim", "Paths", "Taşıma", "Handling", "Uygulama", "Scenarios",
        "Seçili: ", "Selected: ",
        // Görevlerin kısa adları
        "Eklem basamağı", "Joint step", "Beşinci derece yörünge", "Quintic trajectory", "Kartezyen hedef", "Cartesian target",
        "Çember izleme", "Circle tracking", "A→B taşıma", "Carry A→B", "Şekil ve yazı çizimi", "Shapes and text",
        "Basket atışı", "Basketball shot", "Kutuya bırakma", "Drop into box", "Engelden kaçınma", "Obstacle avoidance",
        "Üst üste dizme", "Stacking", "Reçel paketleme", "Jam packing", "Restoran kapısı", "Restaurant door",
        // Bir satırlık açıklamalar
        "Dört eklem aynı anda yeni açılara sıçrar.", "All four joints jump to new angles at once.",
        "Eklemler T sürede yumuşakça hedef açılara gider.", "The joints glide smoothly to the target angles in time T.",
        "Ters kinematikle uç verilen x, y, z noktasına gider.", "Inverse kinematics takes the tool to the given x, y, z.",
        "Uç, verilen merkezin çevresinde çember izler.", "The tool traces a circle around the given centre.",
        "Bloğu A'dan alıp B'ye bırakır, sonra geri getirir.", "Picks the block at A, places it at B, then brings it back.",
        "Kalemle kâğıda şekil, yazı ya da serbest çizim.", "Pen on paper: a shape, text or a freehand sketch.",
        "Topu kafasının üstünden potaya fırlatır.", "Throws the ball over its head into the hoop.",
        "Bloğu kaidenin üstündeki kutuya bırakır.", "Drops the block into the box on the pedestal.",
        "Bloğu aradaki engelin üstünden aşırarak taşır.", "Carries the block over the obstacle in between.",
        "Üç bloğu sırayla üst üste koyup kule yapar.", "Stacks three blocks one by one into a tower.",
        "Banttaki dört kavanozu yakalayıp koliye dizer.", "Catches four jars on the belt and packs the crate.",
        "Zil çalınca kapıyı açar, tutar ve kapatır.", "Opens, holds and closes the door when the bell rings.",
        // Hızlı çubuk menü kısayolları
        "Yıldız çiz", "Draw star", "Serbest çizim…", "Freehand sketch…",
        "Çizim tahtasını açar; kol çizdiğinizi kâğıda aynen çizer.", "Opens the sketch board; the arm copies your drawing onto the paper.",
    };
}
