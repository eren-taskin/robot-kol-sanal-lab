using System.ComponentModel;
using RobotArm.Simulation.Model;

namespace RobotArm.Simulation.Controllers;

/// <summary>
/// Yük imzalı süper-büküm (PS-STSMC) ayarları: süper-büküm kazançları Λ, k1, k2 (varsayılanları STSMC'ninkiler) ve
/// yük kestiricisinin zaman sabitleri, sınırları ve seçenekleri (RAL-NMP Tablo 2).
/// </summary>
public class PayloadSignatureGains
{
    /// <summary>Kayma yüzeyi eğimi Λ, s = ė + Λe, 1/s.</summary>
    [Category("Süper-büküm"), DisplayName("Λ (1/s)"), Description("Kayma yüzeyi s = ė + Λe. s = 0 olunca hata ė = −Λe ile sönümlenir.")]
    public double[] Lambda { get; set; }

    /// <summary>k1·|s|^½·sign(s) teriminin kazancı.</summary>
    [Category("Süper-büküm"), DisplayName("k1"), Description("Karekök terimi kazancı (STSMC ile aynı varsayılan). Bulanık denetleyici bunu γ ile ölçekler.")]
    public double[] K1 { get; set; }

    /// <summary>v̇ = k2·sign(s) integral teriminin kazancı, rad/s³.</summary>
    [Category("Süper-büküm"), DisplayName("k2 (rad/s³)"), Description("İntegral terimi kazancı (STSMC ile aynı varsayılan). Bulanık denetleyici bunu γ ile ölçekler.")]
    public double[] K2 { get; set; }

    /// <summary>Kestirim artarken zaman sabiti T↑, s.</summary>
    [Category("Yük kestirimi"), DisplayName("T↑ (s)"), Description("Kestirim artarken (r > 0) zaman sabiti. Eksik tahmin kolu düşürdüğü için kısa: yük hızlı öğrenilir.")]
    public double RiseTimeS { get; set; }

    /// <summary>Kestirim azalırken zaman sabiti T↓, s.</summary>
    [Category("Yük kestirimi"), DisplayName("T↓ (s)"), Description("Kestirim azalırken (r ≤ 0) zaman sabiti. Fazla tahmin STSMC için zararsız olduğundan yük yavaş bırakılır.")]
    public double FallTimeS { get; set; }

    /// <summary>Süper-büküm çıkışının alçak geçiren süzgecinin zaman sabiti T_f, s.</summary>
    [Category("Yük kestirimi"), DisplayName("T_f (s)"), Description("Süper-büküm çıkışı u bu zaman sabitiyle süzülür (örneklemeli döngünün titreşimi atılır).")]
    public double FilterTimeS { get; set; }

    /// <summary>Kestirimin üst sınırı m_max, kg.</summary>
    [Category("Yük kestirimi"), DisplayName("m_max (kg)"), Description("Kestirim [0, m_max] aralığına kırpılır; model fiziksel kalır.")]
    public double MaxPayloadKg { get; set; }

    /// <summary>İmzanın en küçük büyüklüğü Y_min, N·m/kg; altında kestirim tutulur.</summary>
    [Category("Yük kestirimi"), DisplayName("Y_min (N·m/kg)"), Description("|Y| bundan küçükse yük görülemez (ör. yörüngede, ya da takım taban ekseninin üstünde); kestirim tutulur.")]
    public double MinSignature { get; set; }

    /// <summary>Kestirimin üst sınırdan başlayıp başlamayacağı.</summary>
    [Category("Yük kestirimi"), DisplayName("Üst sınırdan başla"), Description("Açıksa m̂(0) = m_max (başlangıç hatası güvenli yanda), kapalıysa m̂(0) = tahmini yük.")]
    public bool StartAtMax { get; set; }

    /// <summary>Bulanık kazanç denetleyicisinin açık olup olmadığı.</summary>
    [Category("Bulanık denetleyici"), DisplayName("Bulanık kazanç açık"), Description("Açıksa k1 ve k2, kayma büyüklüğüne ve kestirimin değişme hızına göre γ ∈ [0,4; 1] ile ölçeklenir.")]
    public bool FuzzyEnabled { get; set; }

    /// <summary>Kestirim değişince v'nin tork sıçramasız aktarılıp aktarılmayacağı.</summary>
    [Category("Bulanık denetleyici"), DisplayName("Sarsıntısız aktarım"), Description("Açıksa m̂ değişince modelin üstlendiği ivme v'den, süzgeçten ve istenen ivmeden düşülür; tork sıçramaz.")]
    public bool BumplessTransfer { get; set; }

    /// <summary>Varsayılanlar: STSMC kazançları, T↑ = T_f = 0,02 s, T↓ = 0,1 s, m_max = 0,5 kg, Y_min = 0,2 N·m/kg, bulanık açık.</summary>
    public static PayloadSignatureGains Default()
    {
        SuperTwistingGains st = SuperTwistingGains.Default();
        PayloadSignatureGains g = new PayloadSignatureGains();
        g.Lambda = st.Lambda;
        g.K1 = st.K1;
        g.K2 = st.K2;
        g.RiseTimeS = 0.02;
        g.FallTimeS = 0.1;
        g.FilterTimeS = 0.02;
        g.MaxPayloadKg = Payload.MaxMassKg;
        g.MinSignature = 0.2;
        g.StartAtMax = false;
        g.FuzzyEnabled = true;
        g.BumplessTransfer = false;
        return g;
    }

    /// <summary>Derin kopya.</summary>
    public PayloadSignatureGains Clone()
    {
        PayloadSignatureGains c = (PayloadSignatureGains)MemberwiseClone();
        c.Lambda = (double[])Lambda.Clone();
        c.K1 = (double[])K1.Clone();
        c.K2 = (double[])K2.Clone();
        return c;
    }
}
