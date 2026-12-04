using System.Globalization;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Kalemle yazmak için çok basit bir çizgi fontu. Her karakter 4 birim geniş, 6 birim yüksek bir ızgarada
/// kırık çizgilerden (stroke) oluşur; bir çizgi düz dizidir: [u0, v0, u1, v1, ...] (u sağa, v yukarı).
/// Türkçe harflerin noktaları ve çengelleri çizilmez (Ç → C, Ğ → G, İ → I, Ö → O, Ş → S, Ü → U).
/// </summary>
public static class StrokeFont
{
    /// <summary>Izgaranın genişliği, birim.</summary>
    public const int Width = 4;

    /// <summary>Izgaranın yüksekliği, birim.</summary>
    public const int Height = 6;

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Karakteri büyük harfe çevirir ve Türkçe harfleri noktasız/çengelsiz karşılığına indirir.</summary>
    public static char Normalize(char c)
    {
        char u = char.ToUpper(c, Turkish);
        switch (u)
        {
            case 'Ç': return 'C';
            case 'Ğ': return 'G';
            case 'İ': return 'I';
            case 'Ö': return 'O';
            case 'Ş': return 'S';
            case 'Ü': return 'U';
            default: return u;
        }
    }

    /// <summary>Karakter çizilebiliyor mu (boşluk da çizilebilir sayılır, çizgisi yoktur).</summary>
    public static bool Supports(char c)
    {
        return Glyph(Normalize(c)) != null;
    }

    /// <summary>Karakterin çizgileri; desteklenmeyen karakterde null, boşlukta boş dizi.</summary>
    public static int[][] Glyph(char c)
    {
        char n = Normalize(c);
        if (n == ' ')
            return new int[0][];
        if (n == '-')
            return S(new[] { 1, 3, 3, 3 });
        return n >= '0' && n <= '9' ? Digit(n) : Letter(n);
    }

    // Harflerin çizgileri; desteklenmeyen harfte null.
    private static int[][] Letter(char c)
    {
        switch (c)
        {
            case 'A': return S(new[] { 0, 0, 2, 6, 4, 0 }, new[] { 1, 3, 3, 3 });
            case 'B': return S(new[] { 0, 0, 0, 6, 3, 6, 4, 5, 4, 4, 3, 3, 0, 3 }, new[] { 3, 3, 4, 2, 4, 1, 3, 0, 0, 0 });
            case 'C': return S(new[] { 4, 6, 0, 6, 0, 0, 4, 0 });
            case 'D': return S(new[] { 0, 0, 0, 6, 2, 6, 4, 4, 4, 2, 2, 0, 0, 0 });
            case 'E': return S(new[] { 4, 6, 0, 6, 0, 0, 4, 0 }, new[] { 0, 3, 3, 3 });
            case 'F': return S(new[] { 4, 6, 0, 6, 0, 0 }, new[] { 0, 3, 3, 3 });
            case 'G': return S(new[] { 4, 6, 0, 6, 0, 0, 4, 0, 4, 3, 2, 3 });
            case 'H': return S(new[] { 0, 0, 0, 6 }, new[] { 4, 0, 4, 6 }, new[] { 0, 3, 4, 3 });
            case 'I': return S(new[] { 2, 0, 2, 6 }, new[] { 1, 6, 3, 6 }, new[] { 1, 0, 3, 0 });
            case 'J': return S(new[] { 4, 6, 4, 0, 0, 0, 0, 2 });
            case 'K': return S(new[] { 0, 0, 0, 6 }, new[] { 4, 6, 0, 3, 4, 0 });
            case 'L': return S(new[] { 0, 6, 0, 0, 4, 0 });
            case 'M': return S(new[] { 0, 0, 0, 6, 2, 3, 4, 6, 4, 0 });
            case 'N': return S(new[] { 0, 0, 0, 6, 4, 0, 4, 6 });
            case 'O': return S(new[] { 0, 0, 0, 6, 4, 6, 4, 0, 0, 0 });
            case 'P': return S(new[] { 0, 0, 0, 6, 4, 6, 4, 3, 0, 3 });
            case 'R': return S(new[] { 0, 0, 0, 6, 4, 6, 4, 3, 0, 3, 4, 0 });
            case 'S': return S(new[] { 4, 6, 0, 6, 0, 3, 4, 3, 4, 0, 0, 0 });
            case 'T': return S(new[] { 0, 6, 4, 6 }, new[] { 2, 6, 2, 0 });
            case 'U': return S(new[] { 0, 6, 0, 0, 4, 0, 4, 6 });
            case 'V': return S(new[] { 0, 6, 2, 0, 4, 6 });
            case 'Y': return S(new[] { 0, 6, 2, 3, 4, 6 }, new[] { 2, 3, 2, 0 });
            case 'Z': return S(new[] { 0, 6, 4, 6, 0, 0, 4, 0 });
            default: return null;
        }
    }

    // Rakamların çizgileri.
    private static int[][] Digit(char c)
    {
        switch (c)
        {
            case '0': return S(new[] { 0, 0, 0, 6, 4, 6, 4, 0, 0, 0, 4, 6 });
            case '1': return S(new[] { 1, 5, 2, 6, 2, 0 }, new[] { 1, 0, 3, 0 });
            case '2': return S(new[] { 0, 6, 4, 6, 4, 3, 0, 3, 0, 0, 4, 0 });
            case '3': return S(new[] { 0, 6, 4, 6, 4, 0, 0, 0 }, new[] { 1, 3, 4, 3 });
            case '4': return S(new[] { 3, 0, 3, 6, 0, 2, 4, 2 });
            case '5': return S(new[] { 4, 6, 0, 6, 0, 4, 3, 4, 4, 3, 4, 1, 3, 0, 0, 0 });
            case '6': return S(new[] { 4, 6, 0, 6, 0, 0, 4, 0, 4, 3, 0, 3 });
            case '7': return S(new[] { 0, 6, 4, 6, 1, 0 });
            case '8': return S(new[] { 0, 0, 0, 6, 4, 6, 4, 0, 0, 0 }, new[] { 0, 3, 4, 3 });
            case '9': return S(new[] { 4, 3, 0, 3, 0, 6, 4, 6, 4, 0, 0, 0 });
            default: return null;
        }
    }

    private static int[][] S(params int[][] strokes)
    {
        return strokes;
    }
}
