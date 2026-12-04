namespace RobotArm.Simulation.Kinematics;

/// <summary>
/// OpenMANIPULATOR-X tutucusunun ölçüleri (URDF ve ROBOTIS parça modellerinden): parmakların bilek çerçevesindeki yeri
/// ve açıklığa göre kayması. Arayüz parmak parçalarını bu sabitlerle yerleştirir; çarpışma denetimleri de aynı
/// sabitleri kullanır, böylece ekranda çizilen tutucu ile hesaplanan tutucu aynıdır.
/// </summary>
public static class GripperGeometry
{
    /// <summary>Parmakların bilek çerçevesinde takım ekseni boyunca yeri, m (URDF).</summary>
    public const double FingerX = 0.0817;

    /// <summary>Parmakların bilek çerçevesinde yana (açılma yönünde) yeri, m (URDF).</summary>
    public const double FingerY = 0.021;

    /// <summary>Açıklık 0'da parmağın yana kayması, m.</summary>
    public const double FingerClosedM = 0.0035;

    /// <summary>Açıklık 1'de parmağın yana kayması, m (URDF'teki en geniş açıklık).</summary>
    public const double FingerOpenM = 0.019;

    /// <summary>Parmak uçlarının takım noktasının ötesine uzanması, m (STL'de 20,7 mm).</summary>
    public const double FingertipReachM = 0.021;

    /// <summary>Açıklığa (0..1, dışı kırpılır) göre bir parmağın yana kayması, m.</summary>
    public static double FingerShift(double opening)
    {
        double o = opening < 0.0 ? 0.0 : opening > 1.0 ? 1.0 : opening;
        return FingerClosedM + (FingerOpenM - FingerClosedM) * o;
    }
}
