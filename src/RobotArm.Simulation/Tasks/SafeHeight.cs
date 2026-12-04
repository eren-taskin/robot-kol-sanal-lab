using System;
using System.Collections.Generic;
using RobotArm.Simulation.Collision;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Görev planlarının güvenli yükseklikleri sahneden hesaplanır, sabit sayı yazılmaz. Kural: kol yol üstündeki en yüksek
/// nesnenin üstünden geçerken en alçak noktası (taşınan nesnenin altı ya da parmak uçları) o nesnenin tepesinden en az
/// <see cref="MarginM"/> yukarıdadır. Nesneye inerken, bırakırken ve kavrarken en az <see cref="MinClearanceM"/>
/// açıklık kalır. En alçak noktanın takım noktasına göre yeri kolun gerçek ölçülerinden (<see cref="ArmBody"/>) bulunur.
/// </summary>
public static class SafeHeight
{
    /// <summary>Yol üstündeki en yüksek nesnenin tepesi ile kolun ya da taşınan nesnenin en alçak noktası arasındaki pay, m.</summary>
    public const double MarginM = 0.02;

    /// <summary>Kolun ve taşınan nesnenin engellere hiçbir anda bundan çok yaklaşmaması istenir, m.</summary>
    public const double MinClearanceM = 0.01;

    /// <summary>
    /// Takım noktasının güvenli yüksekliği, m: en yüksek nesnenin tepesi + pay + en alçak noktanın takım noktasının
    /// altındaki uzaklığı.
    /// </summary>
    public static double ToolZ(double tallestTopM, double belowToolM)
    {
        return tallestTopM + MarginM + belowToolM;
    }

    /// <summary>Dik tutucuda (ψ = 90°) taşınan nesne yokken en alçak nokta: parmak uçları, takım noktasının altında, m.</summary>
    public static double EmptyBelowToolM { get { return GripperGeometry.FingertipReachM; } }

    /// <summary>
    /// Tutucudaki bloğun altının takım noktasının altındaki uzaklığı, m: blok takım ekseni boyunca d = kavrama yüksekliği −
    /// yarı kenar ötede, çizimdeki gibi eğilmeden durur (yalnız taban açısı kadar döner).
    /// </summary>
    public static double BlockBelowToolM(double pitchRad)
    {
        double half = PickPlacePlan.BlockSizeM / 2.0;
        return (PickPlacePlan.LowZM - half) * Math.Sin(pitchRad) + half;
    }

    /// <summary>
    /// Tutucunun (bilek gövdesi ve parmaklar) en alçak noktasının takım noktasının altındaki uzaklığı, m, takım eğimi
    /// ψ'de. Kol örnek bir duruşa konup parça kutularından ölçülür (sonuç duruşa değil, yalnız ψ'ye bağlıdır).
    /// </summary>
    public static double GripperBelowToolM(ArmParameters p, double pitchRad)
    {
        IkResult ik = InverseKinematics.Solve(p, 0.15, 0.0, 0.12, pitchRad, true, false);
        if (!ik.Success)
            return GripperGeometry.FingertipReachM;
        double toolZ = LinkFrames.Compute(p, ik.Q)[4].Origin.Z, lowest = double.PositiveInfinity;
        List<ArmPart> parts = ArmBody.At(p, ik.Q, 1.0);
        for (int k = ArmBody.WristIndex; k < parts.Count; k++)
            lowest = Math.Min(lowest, parts[k].Box.MinZ);
        return toolZ - lowest;
    }

    /// <summary>
    /// Kolun verilen yarıçapta (m) dik tutucuyla erişebildiği en yüksek takım noktası, m (1 mm adımla aranır); hiç
    /// erişemiyorsa NaN.
    /// </summary>
    public static double MaxUprightToolZ(ArmParameters p, double radiusM)
    {
        double best = double.NaN;
        for (double z = 0.0; z <= 0.3; z += 0.001)
        {
            if (Reach.Reachable(p, radiusM, z, Math.PI / 2.0))
                best = z;
        }
        return best;
    }
}
