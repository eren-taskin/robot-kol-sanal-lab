using System;
using System.IO;

namespace RobotArmLab.Forms;

/// <summary>
/// Kullanıcının arayüz tercihleri (dil ve tema). %AppData%\RobotArmLab\arayuz.txt dosyasında iki satır olarak
/// saklanır ("dil=tr|en", "tema=koyu|acik"); dosya yoksa veya okunamazsa Türkçe ve koyu tema kullanılır.
/// </summary>
public class UiSettings
{
    /// <summary>Arayüz dili.</summary>
    public Language Language = Language.Turkish;

    /// <summary>Koyu tema mı.</summary>
    public bool Dark = true;

    private static string FilePath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RobotArmLab", "arayuz.txt"); }
    }

    /// <summary>Tercihleri dosyadan okur; dosya yoksa varsayılanları döndürür.</summary>
    public static UiSettings Load()
    {
        UiSettings s = new UiSettings();
        try
        {
            if (!File.Exists(FilePath))
                return s;
            string[] lines = File.ReadAllLines(FilePath);
            for (int k = 0; k < lines.Length; k++)
            {
                if (lines[k].Trim() == "dil=en")
                    s.Language = Language.English;
                if (lines[k].Trim() == "tema=acik")
                    s.Dark = false;
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return s;
    }

    /// <summary>Tercihleri dosyaya yazar; yazılamazsa sessizce vazgeçer (tercih yalnız bu oturumda geçerli kalır).</summary>
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllLines(FilePath, new string[] { Language == Language.English ? "dil=en" : "dil=tr", Dark ? "tema=koyu" : "tema=acik" });
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Tercihleri uygular: temayı ve dili seçer.</summary>
    public void Apply()
    {
        Theme.Use(Dark);
        Lang.Use(Language);
    }
}
