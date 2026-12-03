using System.Collections.Generic;

namespace RobotArmLab.Forms;

/// <summary>
/// Türkçe → İngilizce sözlük. Çiftler düz dizilerde sırayla durur: [Türkçe, İngilizce, Türkçe, ...]. Pairs tam
/// eşleşmeyle (etiketler, düğmeler, seçenekler, görev aşamaları), Fragments metin içinde parça değiştirmeyle
/// (çekirdekten gelen bileşik iletiler) kullanılır. Uzun açıklama metinleri LangText.Notes.cs'tedir.
/// </summary>
public static partial class LangText
{
    private static readonly string[] Pairs =
    {
        // Başlık, hızlı görevler, kartlar, sayfalar
        "Robot Kol Sanal Laboratuvarı", "Robot Arm Virtual Lab",
        "Robot Kol Sanal Laboratuvarı — OpenMANIPULATOR-X", "Robot Arm Virtual Lab — OpenMANIPULATOR-X",
        "ROBOTIS OpenMANIPULATOR-X  ·  KON 445E  ·  dinamik, kontrol ve görevler", "ROBOTIS OpenMANIPULATOR-X  ·  KON 445E  ·  dynamics, control and tasks",
        "▶  Başlat", "▶  Start", "❚❚  Duraklat", "❚❚  Pause", "↺  Sıfırla", "↺  Reset", "Hız", "Speed",
        "Yerçekimi ileri besleme (PD+G)", "Gravity feed-forward (PD+G)", "CSV kaydet", "Save CSV", "Açık", "Light", "Koyu", "Dark",
        "✎  Kalemle yaz:", "✎  Write with pen:", "✍  Yaz", "✍  Write", "★  Yıldız çiz", "★  Draw star",
        "●  Basket at", "●  Shoot hoop", "▣  A→B taşı", "▣  Carry A→B", "Kutuya at", "Drop in box", "KUTU", "BOX", "uç", "tool",
        "💥  Kola dürt", "💥  Push arm", "Bozucu: kola dürtme", "Disturbance: push the arm",
        "Otomatik dürtme (her koşuda aynı anda)", "Automatic push (same time in every run)", "Dürtme anı (s):", "Push time (s):",
        "kola dürtüldü", "arm pushed", "Engel", "Obstacle", "Engelden kaçınma (A→B)", "Obstacle avoidance (A→B)",
        "Engel yüksekliği (mm):", "Obstacle height (mm):", "Engelden kaçın (üstünden aşır)", "Avoid the obstacle (lift over it)",
        "engelin üstüne çıkıyor", "rising over the obstacle", "engelin üstünden geçiyor", "passing over the obstacle",
        "B'ye iniyor", "descending to B",
        "Bant hızı (mm/s):", "Belt speed (mm/s):", "bloğu bekliyor", "waiting for the block", "bloğa yetişiyor", "catching up",
        "bloğun üstünde iniyor", "descending onto the block", "A'ya taşıyor", "carrying to A", "kaçırdı", "missed",
        "bantta", "on the belt", "Çiz", "Draw", "Serbest çizim", "Freehand", "Kola çizdir", "Let the arm draw it",
        "Deneyi kaydet", "Save experiment", "Deney aç", "Open experiment", "Deney dosyası", "Experiment file",
        "Deney dosyası (*.json)|*.json", "Experiment file (*.json)|*.json", "Deney kaydedildi: ", "Experiment saved: ",
        "Deney yüklendi: ", "Experiment loaded: ", "Dosya okunamadı veya yazılamadı: ", "Could not read or write the file: ",
        "Vazgeç", "Cancel", "Kalp", "Heart", "Temizle", "Clear", "Çizim tahtası — kola çizdir", "Sketch board — the arm draws it", "Kule", "Tower", "Blokları üst üste dizme", "Stack the blocks",
        "sonraki bloğa gidiyor", "moving to the next block", "kuleye taşıyor", "carrying to the tower", "yerleştiriyor", "placing", "bantta (kaçtı)", "on the belt (missed)", "banttan düştü", "fell off the belt",
        "Deney ayarları", "Experiment settings", "3B sahne", "3D scene", "Canlı grafikler", "Live plots", "Ayrıntılar", "Details",
        "sol tuş: döndür · sağ tuş: kaydır · tekerlek: yakınlaştır", "left drag: rotate · right drag: pan · wheel: zoom",
        "fareyle üzerinde gezin: değer okuma", "hover to read values",
        "Kol", "Arm", "Ortam ve yük", "Environment and load", "Çözücü", "Solver", "Giriş", "Input", "Kontrol", "Control", "Görev", "Task",
        "Sistem hakkında", "About the system", "Yan görünüm (2B)", "Side view (2D)", "Hızlar q̇", "Velocities q̇", "Torklar τ", "Torques τ",
        "Enerji", "Energy", "Karşılaştır", "Compare", "Varsayılana dön", "Reset to defaults",
        // Okumalar ve grafikler
        "Uç konumu x; y; z", "Tool position x; y; z", "Omuz hatası", "Shoulder error", "Omuz torku", "Shoulder torque",
        "Nesne (blok / top)", "Object (block / ball)", "Görev aşaması", "Task phase",
        "Eklem açıları q (kesikli: referans)", "Joint angles q (dashed: reference)", "Takip hatası e = q_ref − q", "Tracking error e = q_ref − q",
        "Uç konumu", "Tool position", "q1 taban", "q1 base", "q2 omuz", "q2 shoulder", "q3 dirsek", "q3 elbow", "q4 bilek", "q4 wrist",
        "uç (mm, sağ)", "tool (mm, right)", "uç hatası (mm)", "tool error (mm)", "konum (m)", "position (m)", "son · ", "last · ",
        "imleç · ", "cursor · ", "enerji (J)", "energy (J)", "T (kinetik)", "T (kinetic)", "V (potansiyel)", "V (potential)", "komut", "command",
        "uç (takım) hatası (mm)", "tool error (mm)",
        // Karşılaştırma
        "Karşılaştır (aynı deney)", "Compare (same experiment)", "Tabloyu CSV kaydet", "Save table as CSV", "Kontrolcü", "Controller",
        "Not", "Note", "En büyük (rad)", "Max (rad)", "Son (rad)", "Final (rad)", "Takım en büyük (mm)", "Tool max (mm)",
        "Takım son (mm)", "Tool final (mm)", "Oturma (s)", "Settling (s)", "Aşma (%)", "Overshoot (%)", "En büyük |τ| (N·m)", "Max |τ| (N·m)",
        "Doyum (s)", "Saturation (s)", "Titreşim (N·m/s)", "Chattering (N·m/s)", "oturmadı", "not settled",
        // Kontrolcüler, görevler, seçenekler
        "PID (taban çizgisi)", "PID (baseline)", "Hesaplanmış tork (CT)", "Computed torque (CT)",
        "Süper-büküm kayan kip (STSMC)", "Super-twisting sliding mode (STSMC)", "İleri beslemeli süper-büküm (FF-STSMC)",
        "Feed-forward super-twisting (FF-STSMC)", "PD + yerçekimi (PD+G)", "PD + gravity (PD+G)",
        "Eklem basamağı", "Joint step", "Eklem uzayında beşinci derece", "Joint-space quintic",
        "Kartezyen hedef (ters kinematik)", "Cartesian target (inverse kinematics)", "Çember izleme", "Circle tracking",
        "A→B taşıma (blok al-bırak)", "Carry A→B (pick and place)", "Şekil / yazı çizme", "Draw shape / text", "Basket atışı", "Basketball shot",
        "Yüksekteki kutuya bırakma", "Drop into raised box", "Kusursuz", "Perfect", "Kodlayıcı (nicemleme)", "Encoder (quantization)",
        "İdeal tork", "Ideal torque", "Motor (gerilim, zıt EMK, 12 V)", "Motor (voltage, back-EMF, 12 V)", "Tork (N·m)", "Torque (N·m)",
        "Gerilim (V)", "Voltage (V)", "Yatay (z sabit)", "Horizontal (z const.)", "Düşey x–z (y sabit)", "Vertical x–z (y const.)",
        "Kare", "Square", "Üçgen", "Triangle", "Yıldız", "Star", "Yazı", "Text",
        // Ayar etiketleri
        "Açık çevrim", "Open loop", "Kapalı çevrim", "Closed loop", "Kontrolcü:", "Controller:", "Tahmini yük (kg):", "Estimated load (kg):",
        "Örnekleme Ts (ms):", "Sampling Ts (ms):", "Algılayıcı:", "Sensor:", "Sayım / tur:", "Counts / rev:", "Gürültü σ (mrad):", "Noise σ (mrad):",
        "Gürültü tohumu:", "Noise seed:", "Eyleyici:", "Actuator:", "Çözücü:", "Solver:", "Adım h (ms):", "Step h (ms):", "Süre (s):", "Duration (s):",
        "Ortam:", "Environment:", "Yük kütlesi (kg):", "Load mass (kg):", "Görev:", "Task:", "Hedef açılar q1..q4 (°):", "Target angles q1..q4 (°):",
        "Hedef x, y, z (mm):", "Target x, y, z (mm):", "Çember merkezi x, y, z (mm):", "Circle center x, y, z (mm):",
        "Takım eğimi ψ (°):", "Tool pitch ψ (°):", "Dirsek yukarı", "Elbow up", "Başlama anı t0 (s):", "Start time t0 (s):",
        "Hareket süresi T (s):", "Motion time T (s):", "Çember yarıçapı (mm):", "Circle radius (mm):", "Tur süresi (s):", "Period (s):",
        "Düzlem:", "Plane:", "Yaklaşma süresi (s):", "Approach time (s):", "Yumuşak başlama (s):", "Soft start (s):",
        "Al-bırak: yükü kavrama anı (s):", "Pick-up: grasp time (s):", "Blok kütlesi (kg):", "Block mass (kg):", "Şekil:", "Shape:",
        "Yazı (en çok 10 karakter):", "Text (max 10 characters):", "Başlangıca yaklaşma (s):", "Approach to start (s):",
        "Pota uzaklığı (mm):", "Hoop distance (mm):", "Çember yüksekliği (mm):", "Rim height (mm):", "Top kütlesi (kg):", "Ball mass (kg):",
        "Kaide yüksekliği (mm):", "Pedestal height (mm):", "Eklem", "Joint", "Tür", "Type", "Genlik (N·m)", "Amplitude (N·m)",
        "Genlik (V)", "Amplitude (V)", "Frekans (Hz)", "Frequency (Hz)",
        // Görev aşamaları ve durumlar
        "girişler uygulanıyor", "applying inputs", "bekliyor", "waiting", "hedefte tutuyor", "holding target", "hedefe gidiyor", "moving to target",
        "çembere yaklaşıyor", "approaching circle", "çember çiziyor", "tracing circle", "başlangıç noktasına gidiyor", "moving to start",
        "bitti", "done", "uzanıyor", "reaching down", "kavrıyor", "grasping", "kaldırıyor", "lifting", "taşıyor", "carrying",
        "indiriyor", "lowering", "bırakıyor", "releasing", "geri çekiliyor", "retreating", "sonraki çizgiye gidiyor", "moving to next stroke",
        "kalemi indiriyor", "pen down", "çiziyor", "drawing", "kalemi kaldırıyor", "pen up", "atış duruşuna geçiyor", "winding up",
        "nişan alıyor", "aiming", "fırlatıyor", "throwing", "takip hareketi", "follow-through", "kutuya taşıyor", "carrying to box",
        "kutunun üstünde nişan alıyor", "aiming above the box", "Hazır", "Ready", "Süre doldu", "Time up", "Süre doldu.", "Time is up.",
        "yerçekimi ileri besleme açık", "gravity feed-forward on", "yerçekimi ileri besleme kapalı", "gravity feed-forward off",
        "blok yok", "no block", "tutucuda", "in gripper", "masada", "on table", "masada, A alanında", "on table, at A",
        "masada, B alanında", "on table, at B", "havada", "in the air", "Basket!", "Score!", "Kaçtı", "Missed",
        "çembere çarptı", "hit the rim", "panodan sekti", "bounced off board", "düşüyor", "falling", "kutuda!", "in the box!",
        "kutunun dışına düştü", "fell outside the box", "kenara çarptı", "hit the edge", "Ayarlar geçersiz", "Invalid settings",
    };

    // Metin içinde değiştirilen parçalar (uzundan kısaya); bileşik çekirdek iletileri ve hazır ortam adları için.
    private static readonly string[] Fragments =
    {
        "Takım noktası zemine çarptı", "Tool point hit the floor", "sınırını aştı", "exceeded its limit",
        "Durumda NaN veya sonsuz değer oluştu; adım boyunu küçültün.", "NaN or infinite value in the state; reduce the step size.",
        "Yörünge (mikro yerçekimi)", "Orbit (micro-gravity)", "Yüksek g (Jüpiter düzeyi)", "High g (Jupiter level)",
        "ÇARPIŞMA: ", "COLLISION: ", "çarpıştı: ", "collided: ", "üst kol ↔", "upper arm ↔", "ön kol ↔", "forearm ↔", "tutucu ↔", "gripper ↔", "blok ↔", "block ↔",
        "↔ pota direği", "↔ hoop pole", "↔ pano", "↔ board", "↔ engel", "↔ obstacle", "↔ kutu", "↔ box",
        "kule devrildi (", "tower fell (", ". blok)", ". block)", ". blok tutucuda", ". block in gripper", "kulede ", "tower: ",
        "/3 blok", "/3 blocks",
        "Dünya", "Earth", "Ay (g", "Moon (g", "Özel", "Custom", "Eklem ", "Joint ", "top ", "ball ", "blok ", "block ",
        "kutunun dışına düştü", "fell outside the box", "kutuda!", "in the box!", "düşüyor", "falling",
        "Basket!", "Score!", "Kaçtı", "Missed", "havada", "in the air", "tutucuda", "in gripper",
    };

    /// <summary>Tam eşleşme sözlüğünü kurar (açıklama metinleri dahil).</summary>
    public static Dictionary<string, string> Build()
    {
        Dictionary<string, string> d = new Dictionary<string, string>();
        Add(d, Pairs);
        Add(d, Notes);
        Add(d, Presentation);
        Add(d, Door);
        Add(d, Estimate);
        Add(d, Tasks);
        return d;
    }

    /// <summary>Parça değiştirme listesi: [Türkçe, İngilizce, ...].</summary>
    public static string[] FragmentPairs()
    {
        if (allFragments == null)
            allFragments = Join(DoorFragments, Join(Feasibility, Fragments));   // ilk kullanımda: parçalı sınıfın dizileri hazır olur
        return allFragments;
    }

    private static string[] allFragments;

    private static string[] Join(string[] a, string[] b)
    {
        string[] all = new string[a.Length + b.Length];
        a.CopyTo(all, 0);
        b.CopyTo(all, a.Length);
        return all;
    }

    private static void Add(Dictionary<string, string> d, string[] pairs)
    {
        for (int k = 0; k + 1 < pairs.Length; k += 2)
            d[pairs[k]] = pairs[k + 1];
    }
}
