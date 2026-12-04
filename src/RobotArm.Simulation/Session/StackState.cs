using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Kule görevinde blokların durumu. Bloklar başta kendi alanlarındadır; tutucudayken uçla gider; bırakıldığı anda
/// gerçek blok merkezine bakılır: ilk blok masaya, sonrakiler kulenin en üstteki bloğunun üstüne oturur. Blok alttaki
/// bloğun ortasından yatayda yarı kenarından fazla kaymışsa devrilir ve kulenin yanına, masaya düşer.
/// </summary>
public class StackState
{
    private readonly SegmentPlan plan;
    private readonly double approachS;
    private readonly ArmParameters parameters;
    private readonly Point3[] centers = new Point3[StackPlan.Count];
    private bool wasCarrying;
    private int top = -1;   // kulenin en üstteki bloğu (yoksa −1)

    /// <summary>Kule görevinin planı ve kol parametreleriyle blokları ilk yerlerine koyar.</summary>
    public StackState(SegmentPlan plan, double approachS, ArmParameters parameters)
    {
        this.plan = plan;
        this.approachS = approachS;
        this.parameters = parameters;
        for (int k = 0; k < StackPlan.Count; k++)
        {
            Point3 s = StackPlan.Source(k);
            centers[k] = new Point3(s.X, s.Y, DroppedBlock.HalfM);
        }
    }

    /// <summary>Kuleye sağlam oturan blok sayısı.</summary>
    public int Stacked { get { return top + 1; } }

    /// <summary>Devrilen blok varsa sırası (1'den), yoksa 0.</summary>
    public int ToppledBlock { get; private set; }

    /// <summary>Şu an tutucudaki blok (yoksa −1).</summary>
    public int CarriedBlock { get; private set; } = -1;

    /// <summary>Blokların merkezleri, m (tutucudaki blok için son bilinen yer; arayüz onu uçta çizer).</summary>
    public Point3[] Centers { get { return centers; } }

    /// <summary>Kulenin durumu sözle.</summary>
    public string Describe()
    {
        if (ToppledBlock > 0)
            return "kule devrildi (" + ToppledBlock + ". blok)";
        string held = CarriedBlock >= 0 ? " · " + (CarriedBlock + 1) + ". blok tutucuda" : "";
        return "kulede " + Stacked + "/" + StackPlan.Count + " blok" + held;
    }

    /// <summary>Yeni örneklerle blokları günceller: kavrayınca tutucuya alır, bırakınca kuleye koyar ya da devirir.</summary>
    public void Update(List<SimulationSample> samples, ITaskStatus status)
    {
        for (int n = 0; n < samples.Count; n++)
        {
            SimulationSample s = samples[n];
            bool carrying = status.CarryingAt(s.TimeS);
            int leg = StackPlan.LegAt(plan, approachS, s.TimeS);
            Point3 held = LinkFrames.Compute(parameters, s.Q)[4].Apply(PickPlacePlan.LowZM - DroppedBlock.HalfM, 0.0, 0.0);
            if (carrying)
            {
                CarriedBlock = leg;
                centers[leg] = held;
            }
            else if (wasCarrying && CarriedBlock >= 0)
            {
                Release(CarriedBlock, held);
                CarriedBlock = -1;
            }
            wasCarrying = carrying;
        }
    }

    /// <summary>
    /// k. blok released merkeziyle (m) bırakıldı: alttaki bloğa (veya masaya) oturur; alttakinin ortasından yatayda
    /// yarı kenardan fazla kaymışsa devrilir ve kaydığı yöne, kulenin yanına düşer.
    /// </summary>
    public void Release(int k, Point3 released)
    {
        if (top < 0 || ToppledBlock > 0)
        {
            centers[k] = new Point3(released.X, released.Y, DroppedBlock.HalfM);
            if (ToppledBlock == 0)
                top = k;
            return;
        }
        Point3 below = centers[top];
        double dx = released.X - below.X, dy = released.Y - below.Y, d = Math.Sqrt(dx * dx + dy * dy);
        if (d <= DroppedBlock.HalfM)
        {
            centers[k] = new Point3(released.X, released.Y, below.Z + 2.0 * DroppedBlock.HalfM);
            top = k;
        }
        else
        {
            double ux = d > 1e-9 ? dx / d : 1.0, uy = d > 1e-9 ? dy / d : 0.0;   // kaydığı yöne düşer
            centers[k] = new Point3(below.X + ux * 0.04, below.Y + uy * 0.04, DroppedBlock.HalfM);
            ToppledBlock = k + 1;
        }
    }
}
