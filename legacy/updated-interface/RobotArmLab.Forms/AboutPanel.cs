using System.Drawing;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>
/// "Sistem hakkında" sekmesi: hocanın sayfasındaki sistem kartının bizim kolumuza uyarlanmışı. Ne olduğu, durum,
/// giriş, ölçüm, kontrol hedefi, zorluklar, yazılım ve önerilen deney. Yalnız metindir, hesap yapmaz.
/// </summary>
public partial class AboutPanel : UserControl
{
    private static readonly string[] Headings =
    {
        "Nedir", "Durum", "Giriş", "Ölçüm", "Kontrol hedefi", "Zorluklar", "Yazılım", "Önerilen deney",
    };

    private static readonly string[] Texts =
    {
        "ROBOTIS OpenMANIPULATOR-X: tabanı düşey eksen etrafında dönen (q1), ardından omuz, dirsek ve bilek eklemleri "
            + "(q2–q4) kolu öne ve aşağı eğen 4 serbestlik dereceli bir masaüstü kol. Her eklemde bir Dynamixel "
            + "XM430-W350 servo motoru (dişli oranı 353,5) vardır. Bu laboratuvarda kol bir bloğu A alanından alıp B'ye "
            + "bırakır ve geri getirir, bloğu yüksekteki bir kutuya bırakır, topu potaya atar, kâğıda şekil veya yazı "
            + "çizer, noktaya gider ya da çember izler.",
        "Eklem açıları q1…q4 ve eklem hızları q̇1…q̇4 (8 durum değişkeni).",
        "Dört eklem torku τ (ideal tork eyleyicisi, ±4,1 N·m) ya da dört motor gerilimi (DC motor modeli, ±12 V).",
        "Eklem kodlayıcıları: kusursuz ölçüm ya da 4096 sayım/tur nicemleme ve isteğe bağlı gürültü.",
        "Uç noktasını Kartezyen uzayda planlanmış yol boyunca küçük takip hatasıyla götürmek; tutucudaki blok "
            + "kolun yükünü değiştirse de kolu düşürmemek ve eklem sınırlarını aşmamak.",
        "Yol Kartezyen uzayda verilir, motorlar eklem uzayında çalışır: her örnekte ters kinematik gerekir. Ters "
            + "kinematiğin iki çözümü vardır (dirsek yukarı veya aşağı) ve kol tam uzandığında bozulur. Omuz ve "
            + "dirseğin taşıdığı yerçekimi yükü poza ve tutucudaki bloğa göre değişir; kontrolcünün modeli bloğu "
            + "bilmez. Dişli sürtünmesi ve 4,1 N·m tork sınırı kontrolcüyü kısıtlar.",
        "Ters kinematik; beşinci derece zaman ölçeklemeli yörünge üretimi; al-bırak ve çizim aşama makinesi; beş "
            + "kontrolcü (PID, hesaplanmış tork, STSMC, FF-STSMC, PD + yerçekimi); dört ODE çözücüsü (Euler, Heun, RK4, "
            + "Dormand–Prince); kontrolcü karşılaştırması ve CSV kaydı.",
        "Kontrol sekmesinde kapalı çevrim ve \"PD + yerçekimi (PD+G)\" kontrolcüsünü, Görev sekmesinde \"A→B taşıma\" "
            + "görevini seçip başlatın. Koşu sürerken araç çubuğundaki \"Yerçekimi ileri beslemesi\" kutusunun "
            + "işaretini kaldırın: omuz birkaç derece sarkar ve takip hatası grafiğinde görülür; işaretleyince hata "
            + "yeniden sıfıra iner. Sıfırla gerekmez.",
    };

    /// <summary>Metni salt okunur, kaydırılabilir bir kutuya başlıklarla yazar.</summary>
    public AboutPanel()
    {
        RichTextBox box = new RichTextBox();
        box.Dock = DockStyle.Fill;
        box.ReadOnly = true;
        box.BorderStyle = BorderStyle.None;
        box.BackColor = Theme.Panel;
        box.ForeColor = Theme.Ink;
        box.Font = Theme.Body;
        box.DetectUrls = false;
        Padding = new Padding(12, 8, 12, 8);
        BackColor = Theme.Panel;
        bool en = Lang.Current == Language.English;
        string[] heads = en ? HeadingsEn : Headings, texts = en ? TextsEn : Texts;
        Append(box, (en ? "4-joint robot arm" : "4 eklemli robot kol") + " · OpenMANIPULATOR-X\n", Theme.Title, Theme.Accent);
        for (int k = 0; k < heads.Length; k++)
        {
            Append(box, heads[k] + "\n", Theme.BodyBold, Theme.Accent);
            Append(box, texts[k] + "\n\n", Theme.Body, Theme.Ink);
        }
        box.Select(0, 0);
        Controls.Add(box);
    }

    private static void Append(RichTextBox box, string text, Font font, Color color)
    {
        box.SelectionStart = box.TextLength;
        box.SelectionLength = 0;
        box.SelectionFont = font;
        box.SelectionColor = color;
        box.AppendText(text);
    }
}
