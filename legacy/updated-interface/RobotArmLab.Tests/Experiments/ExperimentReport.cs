using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace RobotArmLab.Tests.Experiments;

/// <summary>
/// Deney satırlarını yazar: CSV (satır başına bir koşu, bütün ölçütler, nokta ondalık) ve Markdown tabloları (gruba ve
/// senaryoya göre). Markdown tabloları belgede işaretli bölgeye yazılır; bölgenin dışındaki elle yazılmış metin korunur.
/// Her sütunda duran ya da görevi bitiremeyen koşular dışındaki en iyi (en küçük) değer kalın yazılır.
/// </summary>
public static class ExperimentReport
{
    /// <summary>Tabloların başladığı ve bittiği işaretler.</summary>
    public const string Begin = "<!-- TABLOLAR BAŞI (deney kodu yazar; elle değiştirmeyin) -->", End = "<!-- TABLOLAR SONU -->";

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR"), Inv = CultureInfo.InvariantCulture;

    /// <summary>CSV dosyasını yazar.</summary>
    public static void WriteCsv(string path, List<ExperimentRow> rows)
    {
        StringBuilder b = new StringBuilder();
        b.AppendLine("grup;senaryo;kontrolcu;oracle;sure_s;durma_s;durma_nedeni;carpisma_sayisi;ilk_carpisma;ilk_carpisma_s;gorev_tamam;sonuc;"
            + "en_buyuk_eklem_hatasi_rad;son_tutucu_hatasi_mm;gorev_olcutu_mm;ort_abs_dtau_Nm;tau2_dt;sinirda_s;mhat_yuzde5_s;son_mhat_kg");
        foreach (ExperimentRow r in rows)
        {
            string[] f = { r.Group, r.Scenario, r.Controller, "0", N(r.DurationS), N(r.StopS), r.StopReason, r.Collisions.ToString(Inv),
                r.FirstCollision, N(r.FirstCollisionS), r.Completed ? "1" : "0", r.Outcome, N(r.MaxJointErrorRad), N(r.FinalToolErrorMm),
                N(r.TaskToolErrorMm), N(r.MeanAbsDeltaTauNm), N(r.TorqueSquaredIntegral), N(r.SaturationS), N(r.EstimateSettleS), N(r.EstimateFinalKg) };
            b.AppendLine(string.Join(";", f.Select(x => x.Replace(";", ","))));
        }
        File.WriteAllText(path, b.ToString(), new UTF8Encoding(true));
    }

    /// <summary>Markdown belgesindeki tablo bölgesini yazar (belge yoksa başlıkla kurar).</summary>
    public static void WriteMarkdown(string path, List<ExperimentRow> rows)
    {
        string old = File.Exists(path) ? File.ReadAllText(path) : "# Genişletilmiş karşılaştırma\n\n" + Begin + "\n" + End + "\n";
        int a = old.IndexOf(Begin, StringComparison.Ordinal), e = old.IndexOf(End, StringComparison.Ordinal);
        if (a < 0 || e < a)
            old = old + "\n" + Begin + "\n" + End + "\n";
        a = old.IndexOf(Begin, StringComparison.Ordinal);
        e = old.IndexOf(End, StringComparison.Ordinal);
        string text = old.Substring(0, a + Begin.Length) + "\n\n" + Tables(rows) + old.Substring(e);
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }

    // Grup başlıkları ve senaryo tabloları.
    private static string Tables(List<ExperimentRow> rows)
    {
        StringBuilder b = new StringBuilder();
        foreach (IGrouping<string, ExperimentRow> g in rows.GroupBy(r => r.Group))
        {
            b.AppendLine("### " + g.Key).AppendLine();
            foreach (IGrouping<string, ExperimentRow> sc in g.GroupBy(r => r.Scenario))
                Table(b, sc.Key, sc.ToList());
        }
        return b.ToString();
    }

    private static void Table(StringBuilder b, string title, List<ExperimentRow> rows)
    {
        bool task = rows.Any(r => !double.IsNaN(r.TaskToolErrorMm)), ps = rows.Any(r => !double.IsNaN(r.EstimateFinalKg));
        b.AppendLine("**" + title + "**").AppendLine();
        b.Append("| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) |");
        b.Append(task ? " Görev ölçütü (mm) |" : "").Append(" Ort. \\|Δτ\\| (N·m) | Σ τ²·dt | Sınırda (s) |");
        b.AppendLine(ps ? " m̂ %5 (s) | Son m̂ (kg) |" : "");
        int cols = 9 + (task ? 1 : 0) + (ps ? 2 : 0);
        b.AppendLine("|" + string.Concat(Enumerable.Repeat("---|", cols)));
        List<ExperimentRow> ok = rows.Where(r => !r.Stopped && r.Completed).ToList();
        foreach (ExperimentRow r in rows)
        {
            b.Append("| ").Append(r.Controller).Append(" | ").Append(StopText(r)).Append(" | ").Append(CollisionText(r)).Append(" | ");
            b.Append(r.Completed ? "tamam" : "**bitmedi**").Append(" (").Append(r.Outcome).Append(") | ");
            b.Append(Best(r, ok, x => x.MaxJointErrorRad)).Append(" | ").Append(Best(r, ok, x => x.FinalToolErrorMm)).Append(" | ");
            if (task)
                b.Append(Best(r, ok, x => x.TaskToolErrorMm)).Append(" | ");
            b.Append(Best(r, ok, x => x.MeanAbsDeltaTauNm)).Append(" | ").Append(Best(r, ok, x => x.TorqueSquaredIntegral)).Append(" | ");
            b.Append(T(r.SaturationS)).Append(" |");
            if (ps)
                b.Append(" ").Append(T(r.EstimateSettleS)).Append(" | ").Append(T(r.EstimateFinalKg)).Append(" |");
            b.AppendLine();
        }
        b.AppendLine();
    }

    private static string StopText(ExperimentRow r)
    {
        return r.Stopped ? "⛔ " + T(r.StopS) + " s, " + r.StopReason : "yok";
    }

    private static string CollisionText(ExperimentRow r)
    {
        return r.Collisions == 0 ? "yok" : "⚠ " + r.Collisions + " · ilk " + r.FirstCollision + " (" + T(r.FirstCollisionS) + " s)";
    }

    // Değer; duran ya da bitmeyen koşular dışındaki en küçük değerse kalın.
    private static string Best(ExperimentRow r, List<ExperimentRow> ok, Func<ExperimentRow, double> f)
    {
        double v = f(r);
        if (double.IsNaN(v))
            return "—";
        bool best = ok.Contains(r) && ok.Count > 1 && ok.All(o => double.IsNaN(f(o)) || v <= f(o));
        return best ? "**" + T(v) + "**" : T(v);
    }

    /// <summary>Üç anlamlı basamakla Türkçe sayı; NaN ise "—".</summary>
    public static string T(double v)
    {
        if (double.IsNaN(v))
            return "—";
        double a = Math.Abs(v);
        string fmt = a == 0.0 ? "0" : a >= 100 ? "0" : a >= 10 ? "0.0" : a >= 1 ? "0.00" : a >= 0.01 ? "0.000" : a >= 0.0001 ? "0.00000" : "0.00E+0";
        return v.ToString(fmt, Tr);
    }

    private static string N(double v)
    {
        return double.IsNaN(v) ? "" : v.ToString("R", Inv);
    }
}
