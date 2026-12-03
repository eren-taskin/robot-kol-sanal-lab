using System;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Kapı sahnesinin süsleri (yalnız çizim, fiziğe girmez): kapının üstünde "RESTORAN" yazısı, dışarıda paspas, içeride
/// müşterilerin yürüdüğü zemin şeridi, müşterilerin yerleştirilmesi ve zil yanarken yanıp sönme.
/// </summary>
public partial class DoorProps3D
{
    private const double BlinkS = 0.5;          // zil lambasının yanıp sönme yarı süresi, s
    private const double SignAboveM = 0.014;    // yazının tabela bandının üstünden yüksekliği, m
    private const double SignFontSize = 15.0;   // yazının punto büyüklüğü
    private const double MatDepthM = 0.06;      // paspasın duvardan dışarı uzunluğu, m
    private const double MatMarginM = 0.01;     // paspasın kapı aralığından iki yana taşması, m
    private const double MatThicknessM = 0.002; // paspasın kalınlığı, m
    private const double StripWidthM = 0.05;    // içerideki yürüme şeridinin genişliği, m
    private const double StripThicknessM = 0.0008; // şeridin kalınlığı (zeminle titreşmesin diye çok ince), m
    private static readonly Color Runner = Color.FromRgb(0x7a, 0x16, 0x24);   // girişteki bordo halı

    private bool bellGlowing;

    // Süsler: yazı, paspas ve yürüme şeridi.
    private ModelVisual3D Decor()
    {
        ModelVisual3D d = new ModelVisual3D();
        double cx = SwingDoor.HingeX + SwingDoor.WidthM / 2, outside = SwingDoor.HingeY + DoorScene.WallThicknessM;
        BillboardTextVisual3D sign = new BillboardTextVisual3D();
        sign.Text = Lang.T("RESTORAN");
        sign.Position = new Point3D(cx, SwingDoor.HingeY, DoorScene.WallHeightM + SignAboveM);   // tabelanın üstünde: içeriden de görünür
        sign.FontSize = SignFontSize;
        sign.FontWeight = System.Windows.FontWeights.Bold;
        sign.Foreground = new SolidColorBrush(Colors.Gold);
        sign.Background = Brushes.Transparent;
        d.Children.Add(sign);
        d.Children.Add(Box(cx, outside + MatDepthM / 2, MatThicknessM / 2, SwingDoor.WidthM + 2 * MatMarginM, MatDepthM, MatThicknessM,
            Theme.Material(Theme.ArmDark)));
        double y0 = SwingDoor.HingeY, y1 = CustomerGroup.EndY;
        Material strip = Theme.Material(Runner);
        d.Children.Add(Box(CustomerGroup.PathX, (y0 + y1) / 2, StripThicknessM / 2, StripWidthM, y0 - y1, StripThicknessM, strip));
        return d;
    }

    // Müşterileri yerlerine, baktıkları yöne ve duruşlarına (yürüyor, duruyor, oturuyor) koyar.
    private void PlaceFigures(LiveReadout r)
    {
        for (int k = 0; k < people.Length; k++)
        {
            if (k >= r.Customers.Length || r.Customers[k] == null)
            {
                people[k].Hide();
                continue;
            }
            double heading = k < r.CustomerHeadingRad.Length ? r.CustomerHeadingRad[k] : -Math.PI / 2.0;
            bool seated = k < r.CustomerSeated.Length && r.CustomerSeated[k];
            people[k].Pose(r.Customers[k], heading, seated);
        }
    }

    // Zil lambası: basılınca yarım saniyede bir yanıp söner; malzeme yalnız durum değişince atanır.
    private void UpdateBell(LiveReadout r)
    {
        bool glow = r.ButtonLit && ((int)Math.Floor(r.TimeS / BlinkS)) % 2 == 0;
        if (glow == bellGlowing)
            return;
        bellGlowing = glow;
        bell.Material = glow ? bellLit : bellOff;
    }
}
