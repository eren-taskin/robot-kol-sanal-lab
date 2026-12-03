using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Müşteri figürü (1:10): bacaklar (uyluk, baldır, ayakkabı), kalça, gövde, kollar (üst kol, ön kol, el), boyun, baş ve
/// saç. Ölçüler insan vücudunun boy oranlarındandır; boy Core'daki DoorScene sabitlerinden gelir. Figür yerel çerçevede
/// −y'ye bakar (x yana, z yukarı); kalça, diz, omuz ve dirsek eklemleri yana (x) eksen çevresinde döner. Yürüyüş ve
/// oturuş Human3D.Pose.cs'tedir. Her müşterinin ten, saç, giysi rengi ve boyu farklıdır.
/// </summary>
public partial class Human3D : ModelVisual3D
{
    // Boy oranları (toplam boyun kesri; ortalama yetişkin).
    private const double AnkleF = 0.045, KneeF = 0.285, HipF = 0.53, ShoulderF = 0.815, ElbowF = 0.63, WristF = 0.47;
    private const double HipHalfWidthF = 0.055, ShoulderHalfWidthF = 0.115, NeckTopF = 0.875;
    private const double ThighF = 0.075, ShinF = 0.055, UpperArmF = 0.045, ForearmF = 0.037, HandF = 0.026, NeckF = 0.04;
    private const double TorsoHalfWidthF = 0.12, TorsoHalfDepthF = 0.07, PelvisHalfWidthF = 0.1;
    private const double ShoeLengthF = 0.15, ShoeWidthF = 0.055, ShoeHeightF = 0.04;
    private const double PelvisHalfHeightF = 0.06, ChestRaiseF = 0.02, ChestExtraF = 0.03;   // kalça yarı boyu; göğsün kalça-omuz ortasından yukarı kayması ve fazladan yarı boyu
    private const double ShoeForward = 0.25;   // ayakkabının bilekten öne kayması, ayakkabı boyunun kesri
    private const double HandScale = 1.4;      // elin bileğe göre genişliği
    private const double HairScale = 1.05;     // saçın başa göre büyüklüğü
    private const double HairLift = 0.32;      // saçın baş ortasından yukarı ve geriye kayması, baş yarıçapının kesri (yüz açık kalır)
    private const double LongHairBack = 0.6, LongHairDown = 1.2;            // uzun saçın baş ortasına göre geri ve aşağı kayması, baş yarıçapı
    private const double LongHairWidth = 0.9, LongHairDepth = 0.45, LongHairHeight = 1.3;   // uzun saçın yarı ölçüleri, baş yarıçapı
    private const double HairCapFlat = 0.9;    // saç kubbesinin basıklığı

    private static readonly double[] HeightScale = { 1.0, 0.95, 1.05, 0.97, 1.02 };
    private static readonly Color[] Skin = { Rgb(0xf1, 0xc2, 0x7d), Rgb(0xc6, 0x86, 0x42), Rgb(0xe0, 0xac, 0x69), Rgb(0x8d, 0x55, 0x24), Rgb(0xff, 0xdb, 0xac) };
    private static readonly Color[] Hair = { Rgb(0x2b, 0x1d, 0x14), Rgb(0x0f, 0x0f, 0x0f), Rgb(0xb5, 0x8a, 0x3c), Rgb(0x4a, 0x2c, 0x1a), Rgb(0x9a, 0x9a, 0x9a) };
    private static readonly Color[] Trousers = { Rgb(0x1e, 0x2a, 0x4a), Rgb(0x3b, 0x3b, 0x3b), Rgb(0x6b, 0x5b, 0x3e), Rgb(0x14, 0x14, 0x18), Rgb(0x4a, 0x3a, 0x2c) };
    private static readonly Color[] Shoes = { Rgb(0x1a, 0x10, 0x0a), Rgb(0x22, 0x22, 0x22), Rgb(0x5a, 0x3a, 0x22) };

    private readonly double h;   // bu figürün boyu, m
    private readonly AxisAngleRotation3D[] hip = new AxisAngleRotation3D[2], knee = new AxisAngleRotation3D[2];
    private readonly AxisAngleRotation3D[] shoulder = new AxisAngleRotation3D[2], elbow = new AxisAngleRotation3D[2];
    private readonly AxisAngleRotation3D yaw = new AxisAngleRotation3D(new Vector3D(0, 0, 1), 0.0);
    private readonly TranslateTransform3D place = new TranslateTransform3D();

    /// <summary>k. müşterinin figürünü kurar (renkler ve boy k'ya göre).</summary>
    public Human3D(int k, Color shirt)
    {
        h = (DoorScene.CustomerBodyHeightM + 2 * DoorScene.CustomerHeadRadiusM) * HeightScale[k % HeightScale.Length];
        Material skin = Theme.Material(Skin[k % Skin.Length]);
        Material cloth = Theme.Material(shirt), pants = Theme.Material(Trousers[k % Trousers.Length]);
        for (int s = 0; s < 2; s++)
        {
            Children.Add(Leg(s, pants, Theme.Material(Shoes[k % Shoes.Length])));
            Children.Add(Arm(s, cloth, skin));
        }
        Children.Add(Body(cloth, pants, skin));
        Children.Add(Head(skin, Theme.Material(Hair[k % Hair.Length]), k));
        Transform3DGroup g = new Transform3DGroup();
        g.Children.Add(new RotateTransform3D(yaw));
        g.Children.Add(place);
        Transform = g;
    }

    // Bacak (s = 0 sol, 1 sağ): kalçada dönen uyluk; dizde dönen baldır ve ayakkabı.
    private ModelVisual3D Leg(int s, Material pants, Material shoe)
    {
        double x = (s == 0 ? -1 : 1) * HipHalfWidthF * h, hipZ = HipF * h, kneeZ = KneeF * h, ankleZ = AnkleF * h;
        ModelVisual3D shin = new ModelVisual3D();
        shin.Children.Add(Pipe(new Point3D(x, 0, kneeZ), new Point3D(x, 0, ankleZ), ShinF * h, pants));
        shin.Children.Add(Box(x, -ShoeForward * ShoeLengthF * h, ankleZ / 2, ShoeWidthF * h, ShoeLengthF * h, ShoeHeightF * h, shoe));
        knee[s] = Joint(shin, new Point3D(x, 0, kneeZ));
        ModelVisual3D leg = new ModelVisual3D();
        leg.Children.Add(Pipe(new Point3D(x, 0, hipZ), new Point3D(x, 0, kneeZ), ThighF * h, pants));
        leg.Children.Add(shin);
        hip[s] = Joint(leg, new Point3D(x, 0, hipZ));
        return leg;
    }

    // Kol (s = 0 sol, 1 sağ): omuzda dönen üst kol (gömlek); dirsekte dönen ön kol ve el (ten).
    private ModelVisual3D Arm(int s, Material cloth, Material skin)
    {
        double x = (s == 0 ? -1 : 1) * ShoulderHalfWidthF * h, sz = ShoulderF * h, ez = ElbowF * h, wz = WristF * h;
        ModelVisual3D fore = new ModelVisual3D();
        fore.Children.Add(Pipe(new Point3D(x, 0, ez), new Point3D(x, 0, wz), ForearmF * h, skin));
        fore.Children.Add(Sphere(new Point3D(x, 0, wz - HandF * h / 2), HandF * h / 2 * HandScale, skin));
        elbow[s] = Joint(fore, new Point3D(x, 0, ez));
        ModelVisual3D arm = new ModelVisual3D();
        arm.Children.Add(Pipe(new Point3D(x, 0, sz), new Point3D(x, 0, ez), UpperArmF * h, cloth));
        arm.Children.Add(fore);
        shoulder[s] = Joint(arm, new Point3D(x, 0, sz));
        return arm;
    }

    // Gövde: kalça (pantolon), göğüs (gömlek) ve boyun.
    private ModelVisual3D Body(Material cloth, Material pants, Material skin)
    {
        ModelVisual3D b = new ModelVisual3D();
        double hipZ = HipF * h, shZ = ShoulderF * h;
        b.Children.Add(Ellipsoid(new Point3D(0, 0, hipZ), PelvisHalfWidthF * h, TorsoHalfDepthF * h, PelvisHalfHeightF * h, pants));
        b.Children.Add(Ellipsoid(new Point3D(0, 0, (hipZ + shZ) / 2 + ChestRaiseF * h), TorsoHalfWidthF * h, TorsoHalfDepthF * h,
            (shZ - hipZ) / 2 + ChestExtraF * h, cloth));
        b.Children.Add(Pipe(new Point3D(0, 0, shZ), new Point3D(0, 0, NeckTopF * h), NeckF * h, skin));
        return b;
    }

    // Baş ve saç: saç başın arkasına ve üstüne kayık biraz büyük bir küre; uzun saçlılarda (tek sıradakiler) omuza iner.
    private ModelVisual3D Head(Material skin, Material hair, int k)
    {
        double r = DoorScene.CustomerHeadRadiusM * h / (DoorScene.CustomerBodyHeightM + 2 * DoorScene.CustomerHeadRadiusM);
        double cz = h - r;
        ModelVisual3D head = new ModelVisual3D();
        head.Children.Add(Sphere(new Point3D(0, 0, cz), r, skin));
        head.Children.Add(Ellipsoid(new Point3D(0, HairLift * r, cz + HairLift * r), HairScale * r, HairScale * r, HairCapFlat * HairScale * r, hair));
        if (k % 2 == 1)
            head.Children.Add(Ellipsoid(new Point3D(0, LongHairBack * r, cz - LongHairDown * r), LongHairWidth * r, LongHairDepth * r,
                LongHairHeight * r, hair));
        return head;
    }

    // Parçayı center çevresinde yana (x) eksende döndürecek eklemi kurar ve döndürür.
    private static AxisAngleRotation3D Joint(ModelVisual3D part, Point3D center)
    {
        AxisAngleRotation3D rot = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0.0);
        part.Transform = new RotateTransform3D(rot, center);
        return rot;
    }

    private static Color Rgb(byte r, byte g, byte b) { return Color.FromRgb(r, g, b); }
}
