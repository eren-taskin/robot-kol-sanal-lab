namespace RobotArmLab.Forms;

/// <summary>"Sistem hakkında" metninin İngilizcesi (dil İngilizce seçiliyse gösterilir).</summary>
public partial class AboutPanel
{
    private static readonly string[] HeadingsEn =
    {
        "What it is", "State", "Input", "Measured", "Control goal", "What makes it hard", "Software", "Suggested experiment",
    };

    private static readonly string[] TextsEn =
    {
        "ROBOTIS OpenMANIPULATOR-X: a 4-DOF desktop arm whose base turns about the vertical axis (q1), followed by "
            + "shoulder, elbow and wrist joints (q2–q4) that pitch the arm forward and down. Each joint has a Dynamixel "
            + "XM430-W350 servo (gear ratio 353.5). In this lab the arm carries a block from A to B and back, drops a block "
            + "into a raised box, shoots a ball into a hoop, draws shapes or text on paper, moves to a point or tracks a circle.",
        "Joint angles q1…q4 and joint rates q̇1…q̇4 (8 state variables).",
        "Four joint torques τ (ideal torque actuator, ±4.1 N·m) or four motor voltages (DC motor model, ±12 V).",
        "Joint encoders: perfect measurement, or 4096 counts/rev quantization with optional noise.",
        "Move the tool point along a planned Cartesian path with small tracking error; keep the arm up and within its "
            + "joint limits even when the block in the gripper changes the load.",
        "The path is given in Cartesian space while the motors work in joint space, so every sample needs inverse "
            + "kinematics. It has two solutions (elbow up or down) and breaks down near full stretch. The gravity load on "
            + "shoulder and elbow changes with posture and with the block in the gripper; the controller's model does not "
            + "know about the block. Gear friction and the 4.1 N·m torque limit constrain the controller.",
        "Inverse kinematics; trajectory generation with quintic time scaling; pick-and-place, drawing, throwing and "
            + "box-drop sequencers; five controllers (PID, computed torque, STSMC, FF-STSMC, PD + gravity); four ODE solvers "
            + "(Euler, Heun, RK4, Dormand–Prince); controller comparison and CSV export.",
        "Choose closed loop and the \"PD + gravity (PD+G)\" controller in the Control tab and the \"Carry A→B\" task in "
            + "the Task tab, then start. While it runs, switch off \"Gravity feed-forward\" in the header: the shoulder "
            + "sags by a few degrees and the tracking error plot shows it; switch it back on and the error returns to zero. "
            + "No reset is needed.",
    };
}
