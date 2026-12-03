using System;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Tests;

public class RestaurantTests
{
    // Nokta masanın üstünde mi (m pay ile).
    private static bool OnTable(Point3 p, double m)
    {
        Point3 c = RestaurantLayout.TableCenter;
        return Math.Abs(p.X - c.X) < RestaurantLayout.TableHalfX + m && Math.Abs(p.Y - c.Y) < RestaurantLayout.TableHalfY + m;
    }

    [Fact]
    public void SeatsSurroundTheTableAndFaceIt()
    {
        for (int k = 0; k < RestaurantLayout.SeatCount; k++)
        {
            Point3 s = RestaurantLayout.Seat(k), c = RestaurantLayout.TableCenter;
            Assert.False(OnTable(s, 0.0));
            double toTable = Math.Atan2(c.Y - s.Y, c.X - s.X), facing = RestaurantLayout.SeatFacingRad(k);
            Assert.True(Math.Abs(Math.IEEERemainder(toTable - facing, 2 * Math.PI)) < 70.0 * Math.PI / 180.0, "seat " + k);
            Assert.True(RestaurantLayout.Route(k)[0].Y <= CustomerGroup.ClearY, "yol kapı bölgesinden sonra başlamalı");
        }
    }

    [Fact]
    public void CustomersWalkToTheirChairsAroundTheTableAndSit()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Door;
        s.Closed.DoorCustomers = CustomerGroup.MaxCount;
        s.DurationS = Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed)) + 4.0;
        Assert.Empty(s.Reset());
        double closest = double.PositiveInfinity;
        while (s.CanContinue)
        {
            s.Advance(0.05);
            CustomerGroup g = s.DoorTask.Customers;
            for (int k = 0; k < g.Count; k++)
            {
                Assert.False(OnTable(g.PositionOf(k), 0.0), "müşteri masanın içinden geçti");
                for (int j = 0; j < k; j++)
                {
                    Point3 a = g.PositionOf(k), b = g.PositionOf(j);
                    closest = Math.Min(closest, Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)));
                }
            }
        }
        LiveReadout r = s.Readout();
        for (int k = 0; k < CustomerGroup.MaxCount; k++)
        {
            Assert.True(r.CustomerSeated[k], "müşteri " + k + " oturmadı");
            Assert.Equal(RestaurantLayout.Seat(k).X, r.Customers[k].X, 9);
            Assert.Equal(RestaurantLayout.SeatFacingRad(k), r.CustomerHeadingRad[k], 9);
        }
        Assert.True(closest > 2 * CustomerGroup.RadiusM, "müşteriler birbirinin içinden geçti: " + closest);
    }
}
