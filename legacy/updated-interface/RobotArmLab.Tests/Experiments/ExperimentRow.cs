using System;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Tests.Experiments;

/// <summary>Karşılaştırmadaki bir kontrolcü satırı: kontrolcü türü ve PS-STSMC'nin bulanık ve m̂(0) seçenekleri.</summary>
public class ControllerVariant
{
    /// <summary>Tablodaki adı.</summary>
    public string Label;

    /// <summary>Kontrolcü türü.</summary>
    public ControllerKind Kind;

    /// <summary>PS-STSMC'de bulanık kazanç denetleyicisi açık mı.</summary>
    public bool Fuzzy;

    /// <summary>PS-STSMC'de kestirim en büyük yükten (m̂(0) = m_max) mı başlar.</summary>
    public bool StartAtMax;

    /// <summary>Alanlarla kurar.</summary>
    public ControllerVariant(string label, ControllerKind kind, bool fuzzy, bool startAtMax)
    {
        Label = label;
        Kind = kind;
        Fuzzy = fuzzy;
        StartAtMax = startAtMax;
    }

    /// <summary>PS-STSMC satırı mı.</summary>
    public bool IsPayloadSignature { get { return Kind == ControllerKind.PayloadSignature; } }
}

/// <summary>Bir deney senaryosu: grup (A–E), adı ve oturumu kuran işlev.</summary>
public class Scenario
{
    /// <summary>Grup harfi ve adı ("A · görevler").</summary>
    public string Group;

    /// <summary>Senaryonun adı ("A→B taşıma, 0,1 kg").</summary>
    public string Name;

    /// <summary>Oturumu kurar (kapalı çevrim, görev, yük, ortam, algılayıcı, süre). Kontrolcüyü koşucu yazar.</summary>
    public Action<LabSession> Configure;

    /// <summary>PS-STSMC'nin m̂(0) = m_max satırları da koşulsun mu.</summary>
    public bool WithStartAtMax;

    /// <summary>Görev ölçütünün başladığı an, s (yaklaşmadan sonraki en büyük tutucu hatası; NaN: ölçüt yok).</summary>
    public double TaskMetricFromS = double.NaN;

    /// <summary>Alanlarla kurar.</summary>
    public Scenario(string group, string name, Action<LabSession> configure)
    {
        Group = group;
        Name = name;
        Configure = configure;
    }
}

/// <summary>Bir koşunun bütün ölçütleri (bütün sayılar LabSession koşusundan).</summary>
public class ExperimentRow
{
    /// <summary>Grup, senaryo ve kontrolcü.</summary>
    public string Group = "", Scenario = "", Controller = "";

    /// <summary>Koşu süresi, s (plan süresi + 1 s ya da senaryonun süresi).</summary>
    public double DurationS;

    /// <summary>Durma anı, s (durmadıysa NaN) ve nedeni.</summary>
    public double StopS = double.NaN;

    /// <summary>Durma nedeni (durmadıysa boş).</summary>
    public string StopReason = "";

    /// <summary>Çarpışma sayısı: çarpışmanın başladığı ayrı anlar (canlı denetim, 10 ms'de bir).</summary>
    public int Collisions;

    /// <summary>İlk çarpışma ("parça ↔ nesne") ve anı, s.</summary>
    public string FirstCollision = "";

    /// <summary>İlk çarpışmanın anı, s.</summary>
    public double FirstCollisionS = double.NaN;

    /// <summary>Görev tamamlandı mı ve sonucu sözle.</summary>
    public bool Completed;

    /// <summary>Görevin sonucu sözle ("kutuda", "3/3 blok" ...).</summary>
    public string Outcome = "";

    /// <summary>En büyük eklem hatası, rad.</summary>
    public double MaxJointErrorRad;

    /// <summary>Son örnekteki tutucu hatası, mm.</summary>
    public double FinalToolErrorMm;

    /// <summary>Görev ölçütü: yaklaşmadan sonraki en büyük tutucu hatası, mm (NaN: ölçüt yok).</summary>
    public double TaskToolErrorMm = double.NaN;

    /// <summary>Ortalama |Δτ|: Σ_k Σ_i |τ_i(k) − τ_i(k−1)| / (4·N), N denetim örneği sayısı, N·m.</summary>
    public double MeanAbsDeltaTauNm;

    /// <summary>Σ τ²·dt (uygulanan tork), N²·m²·s.</summary>
    public double TorqueSquaredIntegral;

    /// <summary>Herhangi bir eklemin tork sınırında geçirdiği süre, s.</summary>
    public double SaturationS;

    /// <summary>PS-STSMC: m̂'nin gerçek yükün %5'i içine girme süresi, s (NaN: girmedi ya da PS-STSMC değil).</summary>
    public double EstimateSettleS = double.NaN;

    /// <summary>PS-STSMC: son m̂, kg (PS-STSMC değilse NaN).</summary>
    public double EstimateFinalKg = double.NaN;

    /// <summary>Koşu durdu mu.</summary>
    public bool Stopped { get { return !double.IsNaN(StopS); } }
}
