using System;

namespace RobotArm.Simulation.Controllers;

/// <summary>
/// PS-STSMC'nin bulanık kazanç denetleyicisi: süper-büküm kazançları k1 ve k2 için bir ölçek γ ∈ [0,4; 1] verir.
/// İki giriş [0, 1]'e normalize edilir: kayma büyüklüğü xs = min(max|sᵢ| / 0,05; 1) ve kestirimin değişme hızı
/// xi = min(|Δm̂| / (Ts · 0,5 kg/s); 1). Üç kural: "kayma küçük VE kestirim duruyor → kazanç düşük (0,4)",
/// "kayma büyük → tam kazanç (1)", "kestirim değişiyor → tam kazanç (1)". Ağırlıklı ortalamayla durulanır.
/// Model kestirimle doğru olunca titreşimi azaltır; yük değişirken ya da kayma büyürken tam gürbüzlüğü geri verir.
/// </summary>
public static class FuzzyGainSupervisor
{
    /// <summary>Kayma büyüklüğünün tam "büyük" sayıldığı değer, rad/s.</summary>
    public const double LargeSlidingRadPerS = 0.05;

    /// <summary>Kestirimin tam "değişiyor" sayıldığı hız, kg/s.</summary>
    public const double FastEstimateKgPerS = 0.5;

    /// <summary>"Kayma küçük ve kestirim duruyor" kuralının çıkışı (düşük kazanç).</summary>
    public const double LowScale = 0.4;

    /// <summary>"Kayma büyük" ve "kestirim değişiyor" kurallarının çıkışı (tam kazanç).</summary>
    public const double FullScale = 1.0;

    /// <summary>
    /// Kazanç ölçeği γ: s kayma değişkenleri (4 eleman, rad/s), dmPerSample bu örnekteki kestirim değişimi (kg),
    /// ts örnekleme süresi (s). ts ≤ 0 ise kestirim hızı sıfır sayılır; kural ağırlıklarının toplamı 0 ise 1 döner.
    /// </summary>
    public static double Scale(double[] s, double dmPerSample, double ts)
    {
        double maxS = 0.0;
        for (int i = 0; i < s.Length; i++)
            maxS = Math.Max(maxS, Math.Abs(s[i]));
        double xs = Math.Min(maxS / LargeSlidingRadPerS, 1.0);
        double xi = ts > 0.0 ? Math.Min(Math.Abs(dmPerSample) / (ts * FastEstimateKgPerS), 1.0) : 0.0;
        return Combine(xs, xi);
    }

    /// <summary>Normalize girişlerden (xs, xi ∈ [0, 1]) γ: üç kuralın ağırlıklı ortalaması.</summary>
    public static double Combine(double xs, double xi)
    {
        double w1 = Math.Min(1.0 - xs, 1.0 - xi);   // kayma küçük VE kestirim duruyor
        double w2 = xs;                             // kayma büyük
        double w3 = xi;                             // kestirim değişiyor
        double sum = w1 + w2 + w3;
        if (sum <= 0.0)
            return FullScale;
        return (LowScale * w1 + FullScale * w2 + FullScale * w3) / sum;
    }
}
