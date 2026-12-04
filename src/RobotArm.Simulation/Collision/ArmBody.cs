using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;

namespace RobotArm.Simulation.Collision;

/// <summary>Kolun bir parçası: adı, kutusu ve türü (taban, uzuv ya da tutucu).</summary>
public class ArmPart
{
    /// <summary>Parçanın adı ("ön kol", "sol parmak" ...).</summary>
    public string Name;

    /// <summary>Parçanın kutusu, taban çerçevesinde.</summary>
    public OrientedBox Box;

    /// <summary>Tabana bağlı, masaya oturan parça mı (masayla değmesi doğaldır).</summary>
    public bool IsBase;

    /// <summary>Tutucunun parçası mı (bilek gövdesi ya da parmak; kavranan nesneye yaklaşması doğaldır).</summary>
    public bool IsGripper;
}

/// <summary>
/// Kolun çarpışma gövdesi: arayüzün çizdiği ROBOTIS parça modellerini (Assets/OpenManipulatorX/*.stl) saran kutular.
/// Her parça kendi uzuv çerçevesinde boyuna 1–3 dilime bölünmüş, her dilimin kutusu o dilimdeki bütün STL köşelerini
/// içine alır (ölçüler mm, STL'den; test bunu doğrular). Parmaklar açıklığa göre yana kayar
/// (<see cref="GripperGeometry.FingerShift"/>), tıpkı ekrandaki gibi.
/// </summary>
public static class ArmBody
{
    // Dilim tablosu: çerçeve (−1 sabit taban, 0..3 LinkFrames), x0, y0, z0, x1, y1, z1 (mm), parmak yanı (+1 sol, −1 sağ, 0 değil).
    private static readonly double[,] Pieces =
    {
        { -1, -35.2, -14.2, 0.0, 11.2, 14.2, 40.4, 0 },     // link1: sabit taban
        { 0, -23.5, -19.0, 19.0, 23.5, 23.4, 82.8, 0 },     // link2: dönen omuz gövdesi
        { 1, -20.0, -26.0, -20.0, 20.0, 26.0, 40.5, 0 },    // link3: üst kol (omuz servosu)
        { 1, -8.5, -16.0, 40.5, 8.5, 16.0, 96.5, 0 },
        { 1, -11.2, -19.0, 96.5, 47.3, 23.4, 151.5, 0 },
        { 2, -20.0, -26.3, -20.0, 40.5, 26.3, 20.0, 0 },    // link4: ön kol (dirsek servosu)
        { 2, 40.5, -16.0, -10.5, 80.0, 16.0, 10.5, 0 },
        { 2, 80.0, -19.0, -23.5, 147.3, 23.4, 23.5, 0 },
        { 3, -20.0, -26.0, -20.0, 30.8, 26.0, 35.2, 0 },    // link5: bilek ve tutucu gövdesi
        { 3, 30.8, -19.3, -21.0, 61.0, 19.3, 39.8, 0 },
        { 3, 61.0, -64.3, -23.0, 68.4, 64.3, 37.8, 0 },
        { 3, 58.6, 8.9, -29.0, 88.9, 48.6, 29.0, 1 },       // sol parmak (gripper_left_palm)
        { 3, 88.9, 17.9, -17.5, 121.1, 41.4, 17.5, 1 },
        { 3, 121.1, 21.0, -13.1, 146.7, 33.2, 13.1, 1 },
        { 3, 58.6, -48.6, -29.0, 88.9, -8.9, 29.0, -1 },    // sağ parmak (gripper_right_palm)
        { 3, 88.9, -41.4, -17.5, 121.1, -17.9, 17.5, -1 },
        { 3, 121.1, -33.2, -13.1, 146.7, -21.0, 13.1, -1 },
    };

    private static readonly string[] Names = { "taban", "omuz gövdesi", "üst kol", "üst kol", "üst kol", "ön kol", "ön kol", "ön kol",
        "bilek", "bilek", "tutucu gövdesi", "sol parmak", "sol parmak", "sol parmak", "sağ parmak", "sağ parmak", "sağ parmak" };

    /// <summary>Bilek çerçevesindeki ilk parçanın sırası: bundan sonrakiler bilek, tutucu gövdesi ve parmaklardır.</summary>
    public const int WristIndex = 8;

    /// <summary>Parça sayısı.</summary>
    public static int Count { get { return Names.Length; } }

    /// <summary>Kolun q açılarında ve tutucu açıklığında (0..1) bütün parçaları.</summary>
    public static List<ArmPart> At(ArmParameters p, double[] q, double opening)
    {
        Frame3[] frames = LinkFrames.Compute(p, q);
        Frame3 fixedBase = new Frame3();
        fixedBase.Origin = new Point3(0.0, 0.0, 0.0);
        fixedBase.Rotation = new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 };
        double shift = GripperGeometry.FingerShift(opening) * 1000.0;
        List<ArmPart> parts = new List<ArmPart>(Names.Length);
        for (int k = 0; k < Names.Length; k++)
        {
            int frame = (int)Pieces[k, 0];
            double dy = Pieces[k, 7] * shift;
            Frame3 f = frame < 0 ? fixedBase : frames[frame];
            ArmPart part = new ArmPart();
            part.Name = Names[k];
            part.IsBase = frame <= 0;
            part.IsGripper = k >= 10;
            part.Box = OrientedBox.InFrame(f, Pieces[k, 1] / 1000.0, (Pieces[k, 2] + dy) / 1000.0, Pieces[k, 3] / 1000.0,
                Pieces[k, 4] / 1000.0, (Pieces[k, 5] + dy) / 1000.0, Pieces[k, 6] / 1000.0);
            parts.Add(part);
        }
        return parts;
    }

    /// <summary>
    /// Parçanın yerel kutusu (mm, açıklık 0'da kaymasız), çerçevesi ve parmak yanı: testler STL köşelerinin kutuların
    /// içinde kaldığını bununla denetler.
    /// </summary>
    public static double[] Piece(int k)
    {
        double[] r = new double[8];
        for (int i = 0; i < 8; i++)
            r[i] = Pieces[k, i];
        return r;
    }
}
