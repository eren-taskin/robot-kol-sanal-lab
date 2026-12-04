using System.ComponentModel;

namespace RobotArm.Simulation.Controllers;

/// <summary>
/// PD + yerçekimi kontrolcüsünün kazançları, eklem başına (4 eleman). Varsayılanlar PID'in Kp ve Kd'siyle aynıdır;
/// böylece iki kontrolcü arasındaki fark yalnız "yerçekimini integral mi, model mi karşılıyor" sorusudur.
/// </summary>
public class PdGravityGains
{
    /// <summary>Oransal kazanç Kp, N·m/rad.</summary>
    [Category("PD + yerçekimi"), DisplayName("Kp (N·m/rad)"), Description("Oransal kazanç: hata 1 rad iken üretilen tork.")]
    public double[] Kp { get; set; }

    /// <summary>Türev kazancı Kd, N·m·s/rad.</summary>
    [Category("PD + yerçekimi"), DisplayName("Kd (N·m·s/rad)"), Description("Türev kazancı: hız hatasına karşı sönüm.")]
    public double[] Kd { get; set; }

    /// <summary>Kp = [6, 6, 6, 2], Kd = [0,3; 0,6; 0,3; 0,05] (PID ile aynı).</summary>
    public static PdGravityGains Default()
    {
        PdGravityGains g = new PdGravityGains();
        g.Kp = new double[] { 6.0, 6.0, 6.0, 2.0 };
        g.Kd = new double[] { 0.3, 0.6, 0.3, 0.05 };
        return g;
    }

    /// <summary>Derin kopya (diziler de kopyalanır).</summary>
    public PdGravityGains Clone()
    {
        PdGravityGains c = new PdGravityGains();
        c.Kp = (double[])Kp.Clone();
        c.Kd = (double[])Kd.Clone();
        return c;
    }
}
