namespace RobotArmLab.Forms;

/// <summary>
/// Kolun yapamadığı görevlerin nedenlerinin (Core'daki TaskFeasibility) İngilizcesi. Nedenler sayı içerdiği için tam
/// eşleşmeyle değil, sabit parçaları değiştirilerek çevrilir; ayrıca hata şeridinin ve blok yeri satırının yazıları.
/// </summary>
public static partial class LangText
{
    private static readonly string[] Feasibility =
    {
        "Kol bunu yapamaz", "The arm cannot do this", "Kapat", "Close", "Blok yeri x / y (mm):", "Block position x / y (mm):",
        "Kol bloğu dik tutucuyla hiçbir yerde kavrayamıyor: kol ölçülerini ve eklem sınırlarını denetleyin.",
        "The arm cannot grasp the block anywhere with a vertical gripper: check the arm dimensions and joint limits.",
        "Kol bloğa uzanamıyor: blok tabandan ", "The arm cannot reach the block: the block is ",
        " mm uzakta, kol dik tutucuyla en çok ", " mm from the base, with a vertical gripper the arm reaches at most ",
        " mm'ye erişir (kavrama aralığı ", " mm (grasp range ",
        "Blok tabana çok yakın: tabandan ", "The block is too close to the base: ",
        " mm uzakta. Kol bloğu dik tutucuyla ancak ", " mm away. With a vertical gripper the arm can only grasp between ",
        " mm arasında kavrayabilir (daha yakında tutucu tabanın gövdesine çarpar).", " mm (closer in, the gripper hits the base).",
        "Blok B alanına çok yakın (", "The block is too close to spot B (", "Blok kutuya çok yakın (", "The block is too close to the box (",
        " mm): aralarında en az ", " mm): keep at least ", " mm olmalı.", " mm between them.",
        "Kutu çok yüksek: kaide ", "The box is too high: with a ",
        " mm iken kol bloğu kutunun ağzına uzatamıyor; 45° eğik tutucuyla en çok ",
        " mm pedestal the arm cannot bring the block over the opening; with the gripper tilted 45° the highest usable pedestal is ",
        " mm'lik kaidedeki kutuya bırakabilir.", " mm.",
        "Kol bloğu bu yerden kutuya hiçbir kaide yüksekliğinde götüremiyor.", "The arm cannot carry the block from here to the box at any pedestal height.",
        "Engel çok yüksek: ", "The obstacle is too tall: the block cannot be lifted over a ",
        " mm'lik engelin üstünden blok aşırılamıyor; kol en çok ", " mm obstacle; the arm clears at most ",
        " mm'lik engeli aşabilir (ya da kaçınmayı kapatın: kol çarpar).", " mm (or switch avoidance off: the arm will collide).",
        "Kol bloğu engelin üstünden hiçbir yükseklikte aşıramıyor.", "The arm cannot lift the block over the obstacle at any height.",
        "karakteri çizilemiyor (harfler, rakamlar, boşluk ve - kullanılabilir).", "cannot be drawn (letters, digits, space and - are allowed).",
        "↔ koli", "↔ crate", "kolide ", "in the crate: ", "/4 kavanoz", "/4 jars", " kavanoz kaçtı", " jar(s) missed", "kavanoz ", "jar ",
        ". kavanoz: ", ". jar: ",
        "Yazı 1 ile ", "The text must have 1 to ", " karakter arasında olmalıdır.", " characters.",
        "Kartezyen hedef masanın altında (z = ", "The Cartesian target is below the table (z = ",
        " mm): takım noktası masanın içine giremez.", " mm): the tool point cannot go into the table.",
        "Kartezyen hedefe uzanılamıyor: hedef tabandan ", "The Cartesian target cannot be reached: it is ",
        "Kartezyen hedef: kol ", "Cartesian target: at ", " eğimle hiçbir yere uzanamaz: yüksekliği ya da takım eğimini değiştirin.",
        " the arm reaches nowhere: change the height or the tool pitch.", " mm uzakta; ", " mm from the base; at ",
        " mm yükseklikte ", " mm height with ", "° eğimle kol ", "° pitch the arm reaches ", " mm arasına uzanır.", " mm.",
        "Yük çok ağır: ", "Load too heavy: with ", " g ile ", " g joint ", ". eklem yalnız yerçekimine karşı ", " needs, against gravity alone, ",
        " N·m ister, motor en çok ", " N·m; the motor gives at most ", " N·m verir. Kol bu görevde en çok ≈ ", " N·m. In this task the arm can carry at most ≈ ",
        " g taşıyabilir.", " g.",
    };
}
