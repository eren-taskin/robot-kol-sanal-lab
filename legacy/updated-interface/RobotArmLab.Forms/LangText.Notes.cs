namespace RobotArmLab.Forms;

/// <summary>Uzun açıklama metinlerinin (panel notları, görev bilgileri, iletiler) İngilizceleri.</summary>
public static partial class LangText
{
    private static readonly string[] Notes =
    {
        "Kol yüksüz başlar ve bu anda \"Ortam ve yük\" sekmesindeki yükü kavrar. Kontrolcünün tahmini yükü (Kontrol sekmesi) değişmez.",
        "The arm starts unloaded and grasps the load from the \"Environment and load\" tab at this time. The controller's estimated load (Control tab) does not change.",
        "Sabit: genlik hep uygulanır. Basamak: t0'dan sonra. Sinüs: genlik · sin(2π f t). Gerilim ±12 V'a, tork ±τmax'a kırpılır.",
        "Constant: amplitude is always applied. Step: after t0. Sine: amplitude · sin(2π f t). Voltage is clipped to ±12 V, torque to ±τmax.",
        "Değişiklikler \"Sıfırla\" (veya bitmiş bir koşudan sonra \"Başlat\") ile uygulanır. Yük takım noktasına bağlı nokta kütledir, en çok 0,5 kg.",
        "Changes are applied with \"Reset\" (or \"Start\" after a finished run). The load is a point mass at the tool point, at most 0.5 kg.",
        "Motor eyleyicisinde çözücü adımı h ≤ 0,2 ms olmalıdır: zıt EMK hafif bileği çok sertleştirir (λ ≈ 5600 1/s), daha büyük adımda RK4 kararlılık sınırına takılır.",
        "With the motor actuator the solver step must be h ≤ 0.2 ms: back-EMF makes the light wrist very stiff (λ ≈ 5600 1/s); with larger steps RK4 hits its stability limit.",
        "Kol bloğu A'dan alıp B'ye (17 cm, −40°) bırakır, sonra geri getirir. A'nın yerini aşağıda değiştirin; kol bloğa erişemiyorsa görev başlamaz ve nedeni yazar (sahnede erişim halkası çizilir).",
        "The arm picks the block at A, places it at B (17 cm, −40°) and brings it back. Move A below; if the arm cannot reach the block the task does not start and the reason is shown (the reach ring is drawn in the scene).",
        "Kol, tutucusundaki kalemle masadaki kâğıda çizer. Harfler, rakamlar, boşluk ve - yazılabilir; Türkçe harfler noktasız çizilir (Ü → U).",
        "The arm draws on the paper with the pen in its gripper. Letters, digits, space and - can be written; Turkish letters are drawn without dots (Ü → U).",
        "Kol topu kafasının üstünden potaya fırlatır; top bırakılınca gerçek uç hızıyla uçar, çembere ve panoya çarpıp sekebilir. CT, STSMC ve FF-STSMC sayı yapar, PID ve PD+G savurmada geri kalır.",
        "The arm throws the ball over its head into the hoop; once released the ball flies with the real tool velocity and may bounce off the rim and the board. CT, STSMC and FF-STSMC score; PID and PD+G lag in the swing.",
        "Kol bloğu A'dan alır (yerini aşağıda değiştirin), tutucuyu 45° eğerek kutunun tam üstüne getirir, dikey iner ve ağzın 1 cm üstünden bırakır. Blok fizikle düşer. Kolun erişemediği yerlerde görev başlamaz, nedeni yazar.",
        "The arm picks the block at A (move it below), tilts the gripper 45°, brings it right above the box, lowers it vertically and releases it 1 cm above the opening. The block falls physically. Where the arm cannot reach, the task does not start and the reason is shown.",
        "Kol bloğu A'dan B'ye taşır; arada bir engel vardır. Kaçınma açıksa tutucuyu 45° eğip bloğu engelin üstünden aşırır; kapalıysa düz taşır ve çarpar (durum etiketi kırmızı: ÇARPIŞMA).",
        "The arm carries the block from A to B with an obstacle in between. With avoidance on it tilts the gripper 45° and lifts the block over the obstacle; with it off it carries straight and hits it (status turns red: COLLISION).",
        "Üç blok 1, 2, 3 alanlarından alınıp K'de üst üste konur; blok alttakinden 12,5 mm'den fazla kayarsa kule devrilir. CT, PID ve PD+G dürtmeyi düzeltir; STSMC ile otomatik dürtme 15,88 s'de olursa 2. blok kayar, kule devrilir.",
        "The blocks at spots 1, 2, 3 are stacked at K; if a block lands more than 12.5 mm off the one below, the tower falls. CT, PID and PD+G correct a push; with STSMC and an automatic push at 15.88 s the 2nd block slips and the tower falls.",
        "Fareyle çizin. Kol her çizgiyi tutucusundaki kalemle masadaki kâğıda aynen çizer (alan 8 cm × 18 cm).",
        "Draw with the mouse. The arm copies every stroke onto the paper with the pen in its gripper (area 8 cm × 18 cm).",
        "Serbest çizim boş: önce çizim tahtasında bir şey çizin.", "The freehand sketch is empty: draw something on the sketch board first.",
        "Görevin süresi ≈ ", "Task duration ≈ ",
        " (bir A→B→A turu, sonra tekrarlar)", " (one A→B→A cycle, then repeats)",
        " (atış ve topun uçuşu)", " (throw and ball flight)",
        ". Çözücü sekmesindeki Süre en az bu kadar olmalıdır.", ". The Duration in the Solver tab must be at least this long.",
        "Yazı geçersiz: desteklenmeyen karakter var ya da yazı boş.", "Invalid text: it has unsupported characters or is empty.",
        "Pota bu konumda erişilemiyor (eklem hızı sınırı 4,8 rad/s).", "The hoop cannot be reached here (joint speed limit 4.8 rad/s).",
        "Kutu bu yükseklikte erişilemiyor (kaideyi alçaltın; en çok ≈ 100 mm).", "The box cannot be reached at this height (lower the pedestal; at most ≈ 100 mm).",
        "Yazılacak bir metin girin (en çok 10 karakter).", "Enter a text to write (at most 10 characters).",
        "Bu metin çizilemiyor: harf, rakam, boşluk ve - kullanın (Türkçe harfler noktasız çizilir).",
        "This text cannot be drawn: use letters, digits, space and - (Turkish letters are drawn without dots).",
        "Görev kurulamadı; Görev sekmesindeki ayarları denetleyin.", "The task could not be set up; check the settings in the Task tab.",
        "Parça modelleri (Assets) bulunamadı; kol kutu ve silindirlerle çiziliyor.", "Part models (Assets) not found; the arm is drawn with boxes and cylinders.",
        "3B görünüm açılamadı, yalnız 2B görünüm kullanılıyor: ", "The 3D view could not be opened; using the 2D view only: ",
        "Dosya yazılamadı: ", "Could not write the file: ", "Bu klasöre yazma izni yok: ", "No permission to write to this folder: ",
    };
}
