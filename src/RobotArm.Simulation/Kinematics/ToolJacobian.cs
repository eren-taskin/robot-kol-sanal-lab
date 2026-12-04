using System;
using RobotArm.Simulation.Model;

namespace RobotArm.Simulation.Kinematics;

/// <summary>
/// Takım noktasının konum Jacobian'ı J_p(q) (3×4): ṗ = J_p q̇. Rapor 2 eş. (9)–(10): düzlemde r ve z'nin eğim
/// eklemlerine göre türevleri, sonra q1 döndürmesi. Takım noktasına etkiyen bir F kuvvetinin eklemlerde yarattığı
/// tork τ = J_pᵀ F'dir (sanal iş ilkesi); kapı görevinde kapının kola tepkisi bununla eklenir.
/// </summary>
public static class ToolJacobian
{
    /// <summary>J_p(q), m/rad; satırlar x, y, z, sütunlar q1..q4.</summary>
    public static double[,] Compute(ArmParameters p, double[] q)
    {
        double[] t = ForwardKinematics.Thetas(q);
        double beta = p.BetaRad;
        double s2 = p.L2M * Math.Sin(t[1] - beta), c2 = p.L2M * Math.Cos(t[1] - beta);
        double s3 = p.L3M * Math.Sin(t[2]), c3 = p.L3M * Math.Cos(t[2]);
        double s4 = p.L4M * Math.Sin(t[3]), c4 = p.L4M * Math.Cos(t[3]);
        double r = c2 + c3 + c4;   // takımın taban eksenine yatay uzaklığı, eş. (2)

        // ∂r/∂q_k ve ∂z/∂q_k (k = 2, 3, 4): q_k, θ_k ve sonraki bütün θ'lara eklenir.
        double[] dr = { -(s2 + s3 + s4), -(s3 + s4), -s4 };
        double[] dz = { -(c2 + c3 + c4), -(c3 + c4), -c4 };

        double cq = Math.Cos(q[0]), sq = Math.Sin(q[0]);
        double[,] j = new double[3, 4];
        j[0, 0] = -r * sq;   // taban dönüşü takımı r yarıçaplı çemberde teğet yönde yürütür
        j[1, 0] = r * cq;
        j[2, 0] = 0.0;
        for (int k = 0; k < 3; k++)
        {
            j[0, k + 1] = dr[k] * cq;
            j[1, k + 1] = dr[k] * sq;
            j[2, k + 1] = dz[k];
        }
        return j;
    }

    /// <summary>Takım noktasının hızı ṗ = J_p q̇, m/s.</summary>
    public static Point3 Velocity(ArmParameters p, double[] q, double[] qd)
    {
        double[,] j = Compute(p, q);
        double[] v = new double[3];
        for (int row = 0; row < 3; row++)
            for (int k = 0; k < 4; k++)
                v[row] += j[row, k] * qd[k];
        return new Point3(v[0], v[1], v[2]);
    }

    /// <summary>Takım noktasındaki F = (fx, fy, fz) kuvvetinin eklem torkları τ = J_pᵀ F, N·m.</summary>
    public static double[] TorqueFromForce(ArmParameters p, double[] q, double fx, double fy, double fz)
    {
        double[,] j = Compute(p, q);
        double[] tau = new double[4];
        for (int k = 0; k < 4; k++)
            tau[k] = j[0, k] * fx + j[1, k] * fy + j[2, k] * fz;
        return tau;
    }
}
