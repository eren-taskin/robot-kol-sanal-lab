using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Masadaki mini basket potası: çember (yatay halka), arkasında dik pano. Ölçüler bir masaüstü oyuncağınınki gibidir:
/// çember iç yarıçapı 6 cm (top yarıçapı 2,2 cm). Pota kolun ileri ekseni (+x) üzerindedir.
/// </summary>
public class Hoop
{
    /// <summary>Çemberin iç yarıçapı, m.</summary>
    public const double RimRadiusM = 0.06;

    /// <summary>Çember telinin yarıçapı, m.</summary>
    public const double RimTubeM = 0.004;

    /// <summary>Pano ile çember arasındaki boşluk, m.</summary>
    public const double BoardGapM = 0.02;

    /// <summary>Panonun yarı genişliği (y yönünde), m.</summary>
    public const double BoardHalfWidthM = 0.10;

    /// <summary>Çemberin ortası (m): x tabandan uzaklık, z yükseklik.</summary>
    public Point3 Center;

    /// <summary>Verilen uzaklık ve yükseklikte (m) bir pota kurar.</summary>
    public Hoop(double distanceM, double heightM)
    {
        Center = new Point3(distanceM, 0.0, heightM);
    }

    /// <summary>Panonun ön yüzünün x konumu, m.</summary>
    public double BoardX { get { return Center.X + RimRadiusM + BoardGapM; } }

    /// <summary>Direğin yarıçapı, m.</summary>
    public const double PoleRadiusM = 0.011;

    /// <summary>Direğin ekseninin x konumu, m (panonun arkasında, masadan panonun üstüne kadar).</summary>
    public double PoleX { get { return BoardX + 0.035; } }

    /// <summary>Panonun alt kenarının yüksekliği, m.</summary>
    public double BoardBottomZ { get { return Center.Z - 0.03; } }

    /// <summary>Panonun üst kenarının yüksekliği, m.</summary>
    public double BoardTopZ { get { return Center.Z + 0.12; } }
}
