using System;
using RobotArm.Simulation.Model;

namespace RobotArm.Simulation.Kinematics;

/// <summary>
/// Bir uzvun taban çerçevesindeki konumu ve yönü: başlangıç noktası (m) ve 3×3 dönme matrisi. Dönme matrisi
/// satır satır düz bir dizide tutulur (R[3·satır + sütun]); sütunları uzvun x, y, z eksenlerinin taban çerçevesindeki
/// yönleridir. 3B görünüm parça modellerini bu çerçevelere oturtur.
/// </summary>
public class Frame3
{
    /// <summary>Çerçevenin başlangıç noktası, m.</summary>
    public Point3 Origin;

    /// <summary>Dönme matrisi, satır satır 9 eleman.</summary>
    public double[] Rotation = new double[9];

    /// <summary>Uzvun kendi çerçevesindeki (x, y, z) noktasını (m) taban çerçevesine taşır: p = O + R·v.</summary>
    public Point3 Apply(double x, double y, double z)
    {
        double[] r = Rotation;
        return new Point3(Origin.X + r[0] * x + r[1] * y + r[2] * z,
            Origin.Y + r[3] * x + r[4] * y + r[5] * z,
            Origin.Z + r[6] * x + r[7] * y + r[8] * z);
    }
}

/// <summary>
/// Uzuv çerçeveleri: ileri kinematiğin eklem noktalarını, dönme matrisleriyle birlikte verir. Eklem 1 düşey z ekseni
/// etrafında, eklem 2–4 uzvun y ekseni etrafında döner; pozitif açı kolu öne ve aşağı yatırır (ROBOTIS URDF'iyle aynı
/// işaret). Her çerçevenin başlangıcı <see cref="ForwardKinematics.JointPositions"/>'taki noktayla aynıdır.
/// </summary>
public static class LinkFrames
{
    /// <summary>
    /// Beş çerçeve (taban çerçevesinde): [0] taban dönüşü (uzuv 1, başlangıç tabanda), [1] omuz (uzuv 2),
    /// [2] dirsek (uzuv 3), [3] bilek (uzuv 4), [4] takım noktası (bilekle aynı yön).
    /// </summary>
    public static Frame3[] Compute(ArmParameters p, double[] q)
    {
        double[] t = ForwardKinematics.Thetas(q);
        Frame3[] f = new Frame3[5];
        f[0] = Make(new Point3(0.0, 0.0, 0.0), q[0], 0.0);
        f[1] = Make(new Point3(0.0, 0.0, p.D1M), q[0], t[1]);
        f[2] = Make(f[1].Apply(p.A2xM, 0.0, p.A2zM), q[0], t[2]);
        f[3] = Make(f[2].Apply(p.L3M, 0.0, 0.0), q[0], t[3]);
        f[4] = Make(f[3].Apply(p.L4M, 0.0, 0.0), q[0], t[3]);
        return f;
    }

    // R = Rz(yaw) · Ry(pitch). Ry(θ) x eksenini aşağı (−z yönüne) yatırır: x' = (cos θ, 0, −sin θ).
    private static Frame3 Make(Point3 origin, double yaw, double pitch)
    {
        double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch);
        Frame3 f = new Frame3();
        f.Origin = origin;
        f.Rotation = new double[]
        {
            cy * cp, -sy, cy * sp,
            sy * cp, cy, sy * sp,
            -sp, 0.0, cp,
        };
        return f;
    }
}
