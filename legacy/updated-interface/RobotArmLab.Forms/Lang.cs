using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;

namespace RobotArmLab.Forms;

/// <summary>Arayüz dili.</summary>
public enum Language
{
    /// <summary>Türkçe (kaynak dil; metinler kodda Türkçe yazılıdır).</summary>
    Turkish,

    /// <summary>İngilizce.</summary>
    English,
}

/// <summary>
/// Arayüz metinlerinin çevirisi. Kodda ve tasarımcı dosyalarında bütün metinler Türkçedir; İngilizce seçiliyse
/// <see cref="T"/> metni sözlükten (<see cref="LangText"/>) İngilizcesine çevirir, sözlükte yoksa Türkçe bırakır.
/// <see cref="Phrase"/> çekirdekten gelen bileşik metinleri ("CT · taşıyor", "Eklem 3 sınırını aştı (t = …)") çevirir;
/// <see cref="Translate"/> pencere kurulurken bütün denetimlerin yazılarını çevirir. Çekirdeğin ayar denetimi
/// iletileri ve kol parametresi adları (özellik tablosu) Türkçe kalır.
/// </summary>
public static class Lang
{
    private static Dictionary<string, string> english;

    /// <summary>Seçili dil.</summary>
    public static Language Current { get; private set; } = Language.Turkish;

    /// <summary>Dili seçer; sayı biçimi de dile uyar (Türkçede ondalık virgül, İngilizcede nokta).</summary>
    public static void Use(Language language)
    {
        Current = language;
        CultureInfo culture = CultureInfo.GetCultureInfo(language == Language.English ? "en-US" : "tr-TR");
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    /// <summary>Türkçe metnin seçili dildeki karşılığı (tam eşleşme).</summary>
    public static string T(string turkish)
    {
        if (Current == Language.Turkish || string.IsNullOrEmpty(turkish))
            return turkish;
        if (english == null)
            english = LangText.Build();
        string en;
        return english.TryGetValue(turkish, out en) ? en : turkish;
    }

    /// <summary>
    /// Bileşik metni çevirir: önce tam eşleşme, sonra " · " ile ayrılmış her parça ayrı ayrı, en sonda bilinen
    /// parçaların (ör. "sınırını aştı", "Dünya") metin içinde değiştirilmesi.
    /// </summary>
    public static string Phrase(string turkish)
    {
        if (Current == Language.Turkish || string.IsNullOrEmpty(turkish))
            return turkish;
        string exact = T(turkish);
        if (exact != turkish)
            return exact;
        if (turkish.Contains(" · "))
        {
            string[] parts = turkish.Split(new string[] { " · " }, System.StringSplitOptions.None);
            for (int k = 0; k < parts.Length; k++)
                parts[k] = Phrase(parts[k]);
            return string.Join(" · ", parts);
        }
        string s = turkish;
        string[] f = LangText.FragmentPairs();
        for (int k = 0; k + 1 < f.Length; k += 2)
            s = s.Replace(f[k], f[k + 1]);
        return s;
    }

    /// <summary>
    /// Denetimi ve altındakileri çevirir (yalnız İngilizcede): yazılar, kart ve başlık alt yazıları, açılır liste ve
    /// işaretli liste seçenekleri (sıraları değişmez), tablo sütun başlıkları. Giriş kutularının içeriğine dokunmaz.
    /// </summary>
    public static void Translate(Control c)
    {
        if (Current == Language.Turkish)
            return;
        if (!(c is TextBoxBase) && !(c is NumericUpDown) && !(c is ComboBox) && !(c is PropertyGrid))
            c.Text = Phrase(c.Text);
        if (c is Card)
            ((Card)c).Subtitle = Phrase(((Card)c).Subtitle);
        if (c is GradientHeader)
            ((GradientHeader)c).Subtitle = Phrase(((GradientHeader)c).Subtitle);
        if (c is ComboBox)
            Items(((ComboBox)c).Items);
        if (c is DataGridView)
        {
            DataGridView g = (DataGridView)c;
            for (int k = 0; k < g.Columns.Count; k++)
                g.Columns[k].HeaderText = Phrase(g.Columns[k].HeaderText);
        }
        if (c is PropertyGrid)
            return;
        for (int k = 0; k < c.Controls.Count; k++)
            Translate(c.Controls[k]);
    }

    // Seçenekleri yerinde çevirir (sıra ve seçim korunur).
    private static void Items(System.Collections.IList items)
    {
        for (int k = 0; k < items.Count; k++)
        {
            string s = items[k].ToString(), t = Phrase(s);
            if (t != s)
                items[k] = t;
        }
    }
}
