using System;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Kolun çevresiyle etkileşimi: çevrenin (ör. tutulan kapının) kola uyguladığı eklem torkları ve her çözücü
/// adımının öncesinde ve sonrasında çağrılan kancalar. Dış tork bir çözücü adımı boyunca sabit tutulur (sıfırıncı
/// derece tutucu); kanca onu her adımın başında yeniden yazar. Kanca yoksa dış tork sıfırdır ve kol eskisi gibidir.
/// </summary>
public partial class OpenLoopSimulator
{
    /// <summary>Çevrenin eklemlere uyguladığı tork, N·m (4 eleman). Motor torkuna eklenir, tork sınırına kırpılmaz.</summary>
    public double[] ExternalTorque { get; } = new double[4];

    /// <summary>Her çözücü adımından hemen önce çağrılır (zaman ve durum adımın başındakidir).</summary>
    public Action<OpenLoopSimulator> BeforeSolverStep { get; set; }

    /// <summary>Her çözücü adımından hemen sonra, kolun yeni durumuyla çağrılır.</summary>
    public Action<OpenLoopSimulator> AfterSolverStep { get; set; }
}
