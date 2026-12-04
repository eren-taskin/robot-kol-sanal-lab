using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Collision;

/// <summary>Bir kolun (gerçek ya da referans) koşu boyunca çarpışma özeti.</summary>
public class AuditTrack
{
    /// <summary>İlk çarpışmanın anı, s (çarpışma yoksa NaN).</summary>
    public double FirstCollisionS = double.NaN;

    /// <summary>İlk çarpışmanın çifti.</summary>
    public PairReading FirstCollision;

    /// <summary>En derin çarpışma.</summary>
    public PairReading Deepest;

    /// <summary>Engellere en küçük açıklık ve anı.</summary>
    public PairReading ClosestMargin = new PairReading();

    /// <summary>En küçük açıklığın anı, s.</summary>
    public double ClosestMarginS = double.NaN;

    /// <summary>Tutucunun kavranan nesneye en yakın hâli.</summary>
    public PairReading ClosestGrip = new PairReading();

    /// <summary>Çarpışan çiftler ("parça ↔ katı"): her birinin ilk anı (s) ve en derin batması (m).</summary>
    public SortedDictionary<string, double[]> CollidingPairs = new SortedDictionary<string, double[]>();

    /// <summary>Çarpışma oldu mu.</summary>
    public bool Collided { get { return FirstCollision != null; } }

    /// <summary>Bir anın ölçümünü ekler.</summary>
    public void Add(ClearanceProbe p, double t)
    {
        foreach (PairReading c in p.Collisions)
        {
            if (FirstCollision == null)
            {
                FirstCollision = c;
                FirstCollisionS = t;
            }
            if (Deepest == null || c.DepthM > Deepest.DepthM)
                Deepest = c;
            double[] seen;
            if (!CollidingPairs.TryGetValue(c.Describe(), out seen))
                CollidingPairs[c.Describe()] = new[] { t, c.DepthM };
            else
                seen[1] = Math.Max(seen[1], c.DepthM);
        }
        if (p.ClosestMargin.DistanceM - p.ClosestMargin.DepthM < ClosestMargin.DistanceM - ClosestMargin.DepthM)
        {
            ClosestMargin = p.ClosestMargin;
            ClosestMarginS = t;
        }
        if (p.ClosestGrip.DistanceM - p.ClosestGrip.DepthM < ClosestGrip.DistanceM - ClosestGrip.DepthM)
            ClosestGrip = p.ClosestGrip;
    }
}

/// <summary>
/// Bir görevin çarpışma denetimi: oturum baştan sona koşturulur; her adımda (1) gerçek kol (simülasyonun q'su) ve
/// (2) referans kol (aynı anın q_ref'i, ileri kinematikle; kontrolcüden bağımsız planlanan yol) sahnenin o anki
/// katılarıyla ölçülür. Hareketli nesneler (bloklar, kavanozlar, kapı, müşteriler) iki ölçümde de oturumdaki yerlerindedir;
/// taşınan nesne her kolun kendi takım çerçevesine bağlanır. Fırlatılmış top ve düşen blok fizik modelleriyle
/// çarpışır; bunların kolla teması burada ölçülmez (top bırakılınca, blok bırakılınca taşınan nesne olmaktan çıkar).
/// </summary>
public class CollisionAudit
{
    /// <summary>Gerçek kolun özeti.</summary>
    public AuditTrack Actual = new AuditTrack();

    /// <summary>Referans kolun özeti.</summary>
    public AuditTrack Reference = new AuditTrack();

    /// <summary>Oturumun durma nedeni ya da hata iletisi (sorun yoksa boş).</summary>
    public string Problem = "";

    /// <summary>Oturumu Sıfırla ile kurar ve stepS adımlarla (s) sonuna dek koşturarak denetler.</summary>
    public static CollisionAudit Run(LabSession s, double stepS)
    {
        return Run(s, stepS, null);
    }

    /// <summary>Denetler; each doluysa her adımdan sonra oturumla çağrılır (görevin ara durumlarını gözlemek için).</summary>
    public static CollisionAudit Run(LabSession s, double stepS, Action<LabSession> each)
    {
        CollisionAudit a = new CollisionAudit();
        s.SpeedFactor = 1.0;
        List<string> errors = s.Reset();
        if (errors.Count > 0)
        {
            a.Problem = string.Join("; ", errors);
            return a;
        }
        a.Measure(s);
        while (s.CanContinue)
        {
            s.Advance(stepS);
            a.Measure(s);
            each?.Invoke(s);
        }
        if (s.IsStopped)
            a.Problem = s.StatusMessage;
        return a;
    }

    // Şu anı iki kol için ölçer.
    private void Measure(LabSession s)
    {
        List<SceneSolid> scene = CollisionScene.Build(s);
        ITaskStatus status = s.TaskStatus;
        double opening = status != null ? status.GripperOpeningAt(s.TimeS) : 1.0;
        double[] q = s.CurrentQRad();
        Actual.Add(MeasureArm(s, q, opening, scene), s.TimeS);
        SimulationSample last = s.History[s.History.Count - 1];
        if (last.QRef != null)
            Reference.Add(MeasureArm(s, last.QRef, opening, scene), s.TimeS);
    }

    private static ClearanceProbe MeasureArm(LabSession s, double[] q, double opening, List<SceneSolid> scene)
    {
        Frame3 tool = LinkFrames.Compute(s.Parameters, q)[4];
        return ClearanceProbe.Measure(ArmBody.At(s.Parameters, q, opening), CollisionScene.Carried(s, tool, q[0]), scene);
    }
}
