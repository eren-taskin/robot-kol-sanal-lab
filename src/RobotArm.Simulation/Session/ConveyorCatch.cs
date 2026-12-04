using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Bir kavanozun banttan yakalanmasının sonucu: kavrama anında (tutucu en alçakta) gerçek uç noktası kavanoza yeterince yakınsa kavanoz
/// yakalanır, değilse blok bantta akmaya devam eder ve bandın sonundan düşer. Görevin aşama bilgisini bu sonuca göre
/// düzeltir (ITaskStatus); tesisin yükü de buna göre değişir (kaçırılan blok kolu yüklemez).
/// </summary>
public class ConveyorCatch : ITaskStatus
{
    /// <summary>Yakalama payı, m: uç noktası bloğun ortasına yatayda ve düşeyde bu kadar yakın olmalı.</summary>
    public const double ToleranceM = 0.012;

    private readonly ConveyorTask task;
    private bool decided;

    /// <summary>Görevi sarar.</summary>
    public ConveyorCatch(ConveyorTask task)
    {
        this.task = task;
    }

    /// <summary>Blok yakalandı mı.</summary>
    public bool Caught { get; private set; }

    /// <summary>Blok kaçırıldı mı (kavrama anı geçti ve uç bloğun üstünde değildi).</summary>
    public bool Missed { get { return decided && !Caught; } }

    /// <summary>Kavrama anında uç noktası ile blok arasındaki uzaklık, m (karar verilmediyse NaN).</summary>
    public double MissDistanceM { get; private set; } = double.NaN;

    /// <summary>Kavrama anı geldiyse gerçek uç konumuna bakıp karar verir.</summary>
    public void Update(List<SimulationSample> samples)
    {
        for (int n = 0; !decided && n < samples.Count; n++)
        {
            SimulationSample s = samples[n];
            if (s.TimeS < task.GraspStartS - 1e-9)
                continue;
            double dx = s.ToolX - ConveyorTask.BeltX, dy = s.ToolY - task.BlockY(s.TimeS), dz = s.ToolZ - ConveyorTask.GraspZM;
            MissDistanceM = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            Caught = Math.Sqrt(dx * dx + dy * dy) < ToleranceM && Math.Abs(dz) < ToleranceM;
            decided = true;
        }
    }

    /// <summary>Görev aşaması; kaçırıldıysa "kaçırdı".</summary>
    public string PhaseAt(double t)
    {
        return Missed && t >= task.GraspStartS ? "kaçırdı" : task.PhaseAt(t);
    }

    /// <summary>Tutucu açıklığı (görevin planı).</summary>
    public double GripperOpeningAt(double t) { return task.GripperOpeningAt(t); }

    /// <summary>Blok tutucuda mı: yalnız yakalandıysa.</summary>
    public bool CarryingAt(double t) { return task.CarryingAt(t) && !Missed; }

    /// <summary>Bu görevde kalem yoktur.</summary>
    public bool DrawingAt(double t) { return false; }

    /// <summary>Bloğun yeri: kaçırıldıysa bantta akmaya devam eder, bandın sonunda düşer.</summary>
    public Point3 BlockPositionAt(double t)
    {
        if (!Missed)
            return task.BlockPositionAt(t);
        double y = Math.Max(task.BlockY(t), ConveyorTask.EndY - 0.03);
        return new Point3(ConveyorTask.BeltX, y, 0.0);
    }

    /// <summary>Bloğun yeri sözle.</summary>
    public string BlockPlaceAt(double t)
    {
        if (!Missed)
            return task.BlockPlaceAt(t);
        return task.BlockY(t) > ConveyorTask.EndY ? "bantta (kaçtı)" : "banttan düştü";
    }
}
