using System;
using System.Collections.Generic;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>Sunum adımında koşu sırasında olan bir şey.</summary>
public enum PresentationEventKind
{
    /// <summary>PD+G'de yerçekimi ileri beslemesini kapatır.</summary>
    GravityOff,

    /// <summary>PD+G'de yerçekimi ileri beslemesini açar.</summary>
    GravityOn,

    /// <summary>Kola dürter (varsayılan itme).</summary>
    Push,
}

/// <summary>Sunum adımının zamanlı olayı: ne ve ne zaman (simülasyon zamanı, s).</summary>
public class PresentationEvent
{
    /// <summary>Olayın anı, s.</summary>
    public double TimeS;

    /// <summary>Olayın türü.</summary>
    public PresentationEventKind Kind;

    /// <summary>Anı ve türüyle bir olay kurar.</summary>
    public PresentationEvent(double timeS, PresentationEventKind kind)
    {
        TimeS = timeS;
        Kind = kind;
    }
}

/// <summary>
/// Sunum modunun bir adımı: başlık, ekranda yazacak açıklama, görev ve kontrolcü, oynatma hızı, (gerekirse) süre ve
/// koşu sırasında olacak olaylar. <see cref="ApplyTo"/> adımı oturuma kurar; olayları <see cref="PresentationRunner"/> uygular.
/// </summary>
public class PresentationStep
{
    /// <summary>Kısa başlık.</summary>
    public string Title = "";

    /// <summary>Ekranda gösterilecek açıklama (ne görülmeli, neden).</summary>
    public string Caption = "";

    /// <summary>Görev.</summary>
    public TaskKind Task = TaskKind.JointQuintic;

    /// <summary>Kontrolcü.</summary>
    public ControllerKind Controller = ControllerKind.ComputedTorque;

    /// <summary>Engelden kaçınma (engel görevinde).</summary>
    public bool AvoidObstacle = true;

    /// <summary>Çizim görevinde yazılacak metin (boşsa şekil yıldızdır).</summary>
    public string Text = "";

    /// <summary>Oynatma hızı (1 gerçek zaman).</summary>
    public double Speed = 1.0;

    /// <summary>Koşu süresi, s; 0 ise görevin süresi + 1 s.</summary>
    public double DurationS;

    /// <summary>Koşu sırasındaki olaylar.</summary>
    public List<PresentationEvent> Events = new List<PresentationEvent>();

    /// <summary>
    /// Adımı oturuma kurar: kapalı çevrim, görev, kontrolcü, yerçekimi ileri beslemesi açık, otomatik dürtme kapalı
    /// (dürtmeler adımın olaylarıdır), hız ve süre. Kolun ve ortamın diğer ayarlarına dokunmaz.
    /// </summary>
    public void ApplyTo(LabSession s)
    {
        ClosedLoopSettings c = s.Closed;
        s.ClosedLoop = true;
        c.Task = Task;
        c.Controller = Controller;
        c.GravityFeedForward = true;
        c.PushEnabled = false;
        c.AvoidObstacle = AvoidObstacle;
        c.DrawingShape = Text.Length > 0 ? DrawingShape.Text : DrawingShape.Star;
        if (Text.Length > 0)
            c.DrawingText = Text;
        s.SpeedFactor = Speed;
        double plan = ClosedLoopBuilder.PlanDurationS(c);
        s.DurationS = DurationS > 0.0 ? DurationS : Math.Ceiling(plan) + 1.0;
    }
}

/// <summary>Bir sunum adımının olaylarını sırayla, zamanı gelince oturuma uygular.</summary>
public class PresentationRunner
{
    private readonly PresentationStep step;
    private int next;

    /// <summary>Adımın olaylarını izlemeye başlar.</summary>
    public PresentationRunner(PresentationStep step)
    {
        this.step = step;
    }

    /// <summary>Zamanı gelmiş olayları uygular; uygulanan olay sayısını döndürür.</summary>
    public int ApplyDue(LabSession s)
    {
        int applied = 0;
        while (next < step.Events.Count && s.TimeS >= step.Events[next].TimeS - 1e-9)
        {
            PresentationEventKind k = step.Events[next].Kind;
            if (k == PresentationEventKind.Push)
                s.Push();
            else
                s.GravityFeedForward = k == PresentationEventKind.GravityOn;
            next++;
            applied++;
        }
        return applied;
    }
}
