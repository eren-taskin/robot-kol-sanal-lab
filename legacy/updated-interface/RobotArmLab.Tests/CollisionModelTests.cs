using System;
using System.Collections.Generic;
using RobotArmLab.Core.Collision;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;

namespace RobotArmLab.Tests;

/// <summary>
/// Çarpışma modelinin kendisi: GJK bilinen uzaklıkları doğru bulur, kesişmeyi tanır; kolun kutuları ekranda çizilen
/// STL parçalarının bütün köşelerini içine alır (kutular gerçek kolu küçük göstermez).
/// </summary>
public class CollisionModelTests
{
    [Fact]
    public void GjkFindsKnownDistancesBetweenBoxesSpheresAndCylinders()
    {
        OrientedBox a = OrientedBox.Aabb(0, 0, 0, 1, 1, 1), b = OrientedBox.Aabb(1.5, 0.2, 0.3, 2, 0.8, 0.6);
        Assert.Equal(0.5, Gjk.Distance(a, b), 9);
        OrientedBox corner = OrientedBox.Aabb(2, 2, 2, 3, 3, 3);
        Assert.Equal(Math.Sqrt(3.0), Gjk.Distance(a, corner), 6);
        Assert.Equal(1.0, Gjk.Distance(a, new SphereShape(new Vec3(0.5, 0.5, 2.5), 0.5)), 6);
        Assert.Equal(0.75, Gjk.Distance(a, DiscHullShape.Upright(new Vec3(2, 0.5, 0), 0.25, 1)), 6);
        Assert.Equal(0.0, Gjk.Distance(a, OrientedBox.Aabb(0.9, 0.9, 0.9, 2, 2, 2)));
        Assert.Equal(0.0, Gjk.Distance(a, new SphereShape(new Vec3(0.5, 0.5, 0.5), 0.1)));
    }

    [Fact]
    public void GjkHandlesRotatedBoxesAndCapsules()
    {
        OrientedBox diamond = OrientedBox.Yawed(new Vec3(0, 0, 0), Math.PI / 4, 1, 1, 1);
        OrientedBox wall = OrientedBox.Aabb(2, -5, -5, 3, 5, 5);
        Assert.Equal(2.0 - Math.Sqrt(2.0), Gjk.Distance(diamond, wall), 6);
        CapsuleShape rod = new CapsuleShape(new Vec3(-1, 3, 0), new Vec3(1, 3, 0), 0.5);
        Assert.Equal(1.5, Gjk.Distance(OrientedBox.Aabb(-1, -1, -1, 1, 1, 1), rod), 6);
        Assert.True(Gjk.Penetration(OrientedBox.Aabb(0, 0, 0, 1, 1, 1), OrientedBox.Aabb(0.8, 0, 0, 2, 1, 1), 7) > 0.1);
    }

    [Theory]
    [InlineData(0.0, 0.0, 0.0, 0.0, 0.0)]
    [InlineData(0.7, -0.9, 0.4, 1.2, 1.0)]
    [InlineData(-1.1, 0.3, -0.6, -0.5, 0.5)]
    public void ArmBoxesEncloseEveryDrawnVertex(double q1, double q2, double q3, double q4, double opening)
    {
        double[] q = { q1, q2, q3, q4 };
        List<ArmPart> parts = ArmBody.At(ArmParameters.Default(), q, opening);
        double worst = 0.0;
        new ArmMesh(1).Visit(q, opening, p =>
        {
            Vec3 v = Vec3.From(p);
            double best = double.PositiveInfinity;
            foreach (ArmPart part in parts)
                best = Math.Min(best, part.Box.SignedDistance(v));
            worst = Math.Max(worst, best);
        });
        Assert.True(worst < 0.0005, "bir STL köşesi kutuların " + (worst * 1000).ToString("0.00") + " mm dışında");
    }
}
