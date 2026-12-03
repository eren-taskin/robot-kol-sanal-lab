using System;
using System.Collections.Generic;
using System.Windows.Forms;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Forms;

/// <summary>
/// Görev yapılamadığında ne olduğunu gösterir: koşu başlamaz, 3B sahnenin üstünde kırmızı şeritte Core'un verdiği
/// neden yazar, durum etiketi kırmızı olur, sahne istenen görevi (ör. bloğun konduğu yeri) ve blok görevlerinde
/// kolun bloğu kavrayabildiği halkayı çizer. Koşu başarıyla kurulunca hepsi kalkar.
/// </summary>
public partial class MainForm
{
    private readonly ProblemBanner problem = new ProblemBanner();

    // Şeridi sahne kartının üstüne yerleştirir.
    private void AddProblemBanner()
    {
        problem.Dock = DockStyle.Top;
        cardScene.Controls.Add(problem);
    }

    // Kurulamayan görevin nedenlerini gösterir.
    private void ShowProblem(List<string> errors)
    {
        string[] lines = new string[errors.Count];
        for (int k = 0; k < errors.Count; k++)
            lines[k] = Lang.Phrase(errors[k]);
        problem.ShowProblem(string.Join(Environment.NewLine, lines));
        statusChip.Set(StatusKind.Fault, lines[0]);
        lblStatus.Text = lines[0];
        if (view3D == null)
            return;
        ShowTask();
        double rMin = double.NaN, rMax = double.NaN;
        bool block = session.ClosedLoop && (session.Closed.Task == TaskKind.PickPlace || session.Closed.Task == TaskKind.BoxDrop);
        if (!block || !TaskFeasibility.GraspRange(session.Parameters, out rMin, out rMax))
            rMin = rMax = double.NaN;
        view3D.SetReach(rMin, rMax);
    }

    // Koşu kuruldu: şerit ve erişim halkası kalkar.
    private void HideProblem()
    {
        problem.Visible = false;
        if (view3D != null)
            view3D.SetReach(double.NaN, double.NaN);
    }
}
