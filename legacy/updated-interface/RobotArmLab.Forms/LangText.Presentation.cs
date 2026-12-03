namespace RobotArmLab.Forms;

/// <summary>Sunum modunun adım başlıkları ve açıklamalarının İngilizceleri.</summary>
public static partial class LangText
{
    private static readonly string[] Presentation =
    {
        "Sunum modu", "Presentation", "Sunum", "Presentation", "Önceki", "Previous", "Sonraki", "Next", "Bitir", "Finish",
        "A→B taşıma", "Carry A→B",
        "Kol bloğu A'dan alıp B'ye bırakıyor. Hesaplanmış tork (CT) referansı neredeyse hatasız izliyor; takip hatası grafiği sıfıra yapışık.",
        "The arm carries the block from A to B. Computed torque (CT) tracks the reference almost perfectly; the tracking error plot stays at zero.",
        "Yerçekimi ileri beslemesi", "Gravity feed-forward",
        "PD + yerçekimi kontrolcüsü. 5. saniyede ĝ(q) ileri beslemesi kapanıyor: omuz birkaç derece sarkıyor (durum etiketi turuncu). 10. saniyede yeniden açılıyor ve hata sıfıra iniyor.",
        "PD + gravity controller. At 5 s the ĝ(q) feed-forward is switched off: the shoulder sags a few degrees (status turns orange). At 10 s it comes back and the error returns to zero.",
        "Kola dürtme", "Pushing the arm",
        "Kol hedefte dururken 4. saniyede uç noktasına 0,1 s'lik bir itme geliyor. Kontrolcü itmeyi ölçemez, yalnız hatayı görür ve kolu geri getirir.",
        "While the arm holds its target, a 0.1 s push hits the tool at 4 s. The controller cannot measure the push, it only sees the error and brings the arm back.",
        "Basket: CT", "Basketball: CT",
        "Kafa üstünden atış. Top bırakıldığı anda kolun gerçek uç hızıyla uçuyor. CT savurmayı iyi izliyor: basket.",
        "Overhead shot. Once released the ball flies with the arm's real tool velocity. CT tracks the swing well: score.",
        "Basket: PID", "Basketball: PID",
        "Aynı atış PID ile. PID savurmada geride kalıyor, top yavaş çıkıyor ve kısa düşüyor.",
        "The same shot with PID. PID lags in the swing, the ball leaves too slowly and falls short.",
        "Engel: kaçınma kapalı", "Obstacle: avoidance off",
        "Blok düz taşınıyor ve aradaki engele çarpıyor: durum etiketi kırmızı (ÇARPIŞMA), çarpışma noktası işaretli.",
        "The block is carried straight and hits the obstacle: the status turns red (COLLISION) and the contact point is marked.",
        "Engel: kaçınma açık", "Obstacle: avoidance on",
        "Kol tutucuyu 45° eğip bloğu engelin üstünden aşırıyor; çarpışma yok.",
        "The arm tilts the gripper 45° and lifts the block over the obstacle; no collision.",
        "Blok bantta akıyor. Kol bloğa yetişip hızını eşliyor, onunla birlikte inip kavrıyor: hareketli hedefi izleme.",
        "The block rides on the belt. The arm catches up, matches its speed, descends with it and grasps it: tracking a moving target.",
        "Üç blok sırayla üst üste konuyor; blok alttakinden 12,5 mm'den fazla kayarsa kule devrilir.",
        "Three blocks are stacked one by one; if a block lands more than 12.5 mm off the one below, the tower falls.",
        "Reçel", "Jam", "REÇEL", "JAM", "Reçel paketleme (bant + koli)", "Jam packing (belt + crate)",
        "banda dönüyor", "returning to the belt", "kavanozu bekliyor", "waiting for the jar", "kavanoza yetişiyor", "catching up with the jar",
        "kavanozla birlikte iniyor", "descending with the jar", "koliye taşıyor", "carrying to the crate",
        "koliye yerleştiriyor", "placing into the crate", "kolide", "in the crate", "kaçırdı", "missed it",
        "Reçel imalathanesi: dört kavanoz bantta sırayla akar. Kol her birine yetişip hızını eşler, kapağından kavrar ve kolinin 2×2 bölmelerine yerleştirir; parmaklar koli duvarlarının üstünde kalır. Kaçan kavanoz banttan düşer.",
        "Jam factory: four jars ride the belt one after another. The arm catches up with each, matches its speed, grips it by the lid and places it into the 2×2 crate; the fingers stay above the crate walls. A missed jar falls off the belt.",
        "kapağından kavrıyor", "gripping by the lid",
        "Reçel paketleme", "Jam packing",
        "Dolum makinesinden çıkan dört kavanoz bantta akıyor; kol her birini yakalayıp kapağından tutarak koliye düzgünce diziyor.",
        "Four jars leave the filling machine on the belt; the arm catches each one and, holding it by the lid, lines them up neatly in the crate.",
        "Kalemle yazı", "Writing with a pen",
        "Kol tutucusundaki kalemle kâğıda KON445E yazıyor; her harf ters kinematikle çizgi çizgi çiziliyor.",
        "The arm writes KON445E with the pen in its gripper; every letter is drawn stroke by stroke with inverse kinematics.",
    };
}
