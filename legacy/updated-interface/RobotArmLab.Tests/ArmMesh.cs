using System;
using System.Collections.Generic;
using System.IO;
using RobotArmLab.Core.Kinematics;

namespace RobotArmLab.Tests;

/// <summary>
/// Testler için kolun gerçek parça modelleri: arayüzün çizdiği ROBOTIS STL dosyalarının köşeleri (üst kol, ön kol,
/// tutucu gövdesi, iki parmak), arayüzdeki yerleşimle. Çarpışma testleri ekranda görünen kolu denetler.
/// </summary>
public class ArmMesh
{
    private readonly List<double[]>[] parts;
    private static readonly int[] FrameOf = { 1, 2, 3, 3, 3 };   // link3, link4, link5, sol ve sağ parmak
    private static readonly int[] Side = { 0, 0, 0, 1, -1 };

    /// <summary>Parçaları yükler; her stride'ıncı köşe alınır (1: hepsi).</summary>
    public ArmMesh(int stride)
    {
        string folder = AssetFolder();
        double fx = GripperGeometry.FingerX, fy = GripperGeometry.FingerY;
        parts = new[] { Load(folder, "link3.stl", 0, 0, stride), Load(folder, "link4.stl", 0, 0, stride),
            Load(folder, "link5.stl", 0, 0, stride), Load(folder, "gripper_left_palm.stl", fx, fy, stride),
            Load(folder, "gripper_right_palm.stl", fx, -fy, stride) };
    }

    /// <summary>Kolun q açılarında ve tutucu açıklığında bütün köşeleri (taban çerçevesinde, m) visit'e verir.</summary>
    public void Visit(double[] q, double opening, Action<Point3> visit)
    {
        Frame3[] frames = LinkFrames.Compute(RobotArmLab.Core.Model.ArmParameters.Default(), q);
        double d = GripperGeometry.FingerShift(opening);
        for (int k = 0; k < parts.Length; k++)
        {
            foreach (double[] v in parts[k])
                visit(frames[FrameOf[k]].Apply(v[0], v[1] + Side[k] * d, v[2]));
        }
    }

    // Arayüzün Assets klasörü: test derlemesinden yukarı çıkılarak bulunur.
    private static string AssetFolder()
    {
        DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "RobotArmLab.Forms")))
            dir = dir.Parent;
        if (dir == null)
            throw new DirectoryNotFoundException("RobotArmLab.Forms klasörü bulunamadı.");
        return Path.Combine(dir.FullName, "RobotArmLab.Forms", "Assets", "OpenManipulatorX");
    }

    private static List<double[]> Load(string folder, string file, double ox, double oy, int stride)
    {
        byte[] d = File.ReadAllBytes(Path.Combine(folder, file));
        int n = BitConverter.ToInt32(d, 80);
        List<double[]> pts = new List<double[]>();
        for (int i = 0; i < n * 3; i += stride)
        {
            int o = 84 + (i / 3) * 50 + 12 + (i % 3) * 12;
            pts.Add(new double[] { BitConverter.ToSingle(d, o) * 0.001 + ox, BitConverter.ToSingle(d, o + 4) * 0.001 + oy,
                BitConverter.ToSingle(d, o + 8) * 0.001 });
        }
        return pts;
    }
}
