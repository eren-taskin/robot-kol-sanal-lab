"""
OMX-TRP verisi: her satırın ölçülen değeri (LaTeX biçiminde), sonucu ve hata kaydı. Değerler 5 Aralık 2026 koşusundan
(tests/RobotArm.Simulation.Tests/bin/Debug/net10.0/omx/*.txt, trx); tarayıcı ölçümleri docs/web_olcumler.md'den.
rapor_uret.py bunu okur, trx ile karşılaştırır ve .tex ile .csv yazar.
"""

DATE = "5 Dec 2026"
BUILD = "1f6ad16*"
OLD_BUILD = "0aac306"

# Sonuç: PASS, FAIL, DEMO (gösterimle doğrulanacak), SHOWN (sunumda gösterilecek).
IT = [
    ("OMX.IT.1", "Forward kinematics", r"Tool at $q=0$: (274.0000, 0.0000, 187.5000)~mm, error 0~m ($\le 10^{-9}$). 16 poses of \texttt{test\_vectors.json}: largest error $2.8\times10^{-17}$~m ($\le 10^{-12}$).", "PASS", ""),
    ("OMX.IT.2", "Inverse kinematics", r"200 targets (seed 445), both elbows: largest $|FK(IK(p))-p|$ $1.1\times10^{-16}$~m ($\le 10^{-9}$). Target 0.5~m from the shoulder (reach 0.3802~m): rejected, \emph{Unreachable}, ``Hedef erişim alanının dışında.''", "PASS", ""),
    ("OMX.IT.3", "Dynamic model against the prototype", r"120 cases (20 states $\times$ 0/0.3/0.5~kg $\times$ Earth/Moon), error relative to the largest entry: $M$ $2.0\times10^{-16}$, $c+g$ $5.2\times10^{-10}$, $\ddot q$ $4.4\times10^{-9}$ (limit $10^{-9}$).", "FAIL", "D-1"),
    ("OMX.IT.4", "Model properties", r"200 poses: largest $|M_{ij}-M_{ji}|$ = 0 ($\le 10^{-12}$), Cholesky 200/200; $g(q)$ vs.\ gradient of $V$: $3.3\times10^{-9}$ relative ($\le 10^{-6}$); $\tau=g(q_0)$ for 1~s: largest speed 0~rad/s ($<10^{-9}$).", "PASS", ""),
    ("OMX.IT.5", "Energy", r"S5: $E_0=0.7575$~J. RK4 $\max|E-E_0| = 8.6\times10^{-9}$~J ($<10^{-6}$); Euler $1.04\times10^{-2}$~J ($>10^{-3}$), energy rises in 100\,\% of the steps; both stop at a joint limit at 0.140~s.", "PASS", ""),
    ("OMX.IT.6", "Order of the solvers", r"Error ratio for $h$ = 0.5 $\to$ 0.25~ms (S1, state at 0.1~s, reference RK4 1~$\mu$s): Euler 2.000, Heun 3.899, \textbf{RK4 20.13} (limit 12.8--19.2). Dormand--Prince: $\max|e_i|/(a_{tol}+r_{tol}|x_i|)$ = \textbf{1.005} (limit 1).", "FAIL", "D-2"),
    ("OMX.IT.7", "Motor model", r"12~V, $\dot q=0$: 4.100000~N\,m. No-load speed $12/(NK_e)$ = 4.8171~rad/s (46.00~rpm), torque there 0 ($\le10^{-9}$). Inverse model over 35 points: $1.8\times10^{-15}$~V ($\le 10^{-12}$). 20~V request gives the 12~V torque (1.546601~N\,m at 3~rad/s).", "PASS", ""),
    ("OMX.IT.8", "Torque limit", r"Test-double controller asks $+10$, then $-10$~N\,m: applied $\tau$ = $+4.1$ / $-4.1$~N\,m on every joint in all 40 logged samples; logged command 10 / $-10$~N\,m.", "PASS", ""),
    ("OMX.IT.9", "Sampling and hold", r"Counting controller called 500 times at 0, 2, \dots, 998~ms (deviation 0~s); 2000 plant samples, 0 with a torque other than the held command. $T_s$ = 2.2~ms rejected: ``Ts, çözücü adımı h'nin tam katı olmalıdır (Ts = 2,2 ms, h = 0,5 ms).''", "PASS", ""),
    ("OMX.IT.10", "PID algorithm", r"Outputs 0.6000, 0.6010, 0.7520, 4.1000, 4.1000, $-4.1000$, 0.6030~N\,m; largest deviation from Table~3 of OMX-TST $1.1\times10^{-16}$ ($\le 10^{-12}$).", "PASS", ""),
    ("OMX.IT.11", "Computed torque, exact model", r"S7, CT: largest joint error $1.68\times10^{-5}$~rad ($\le 10^{-3}$); no stop, ends at 10~s with ``Süre doldu.''", "PASS", ""),
    ("OMX.IT.12", "Super-twisting term", r"$s=+0.01$, $k_1=10$, $k_2=100$, $T_s$ = 2~ms: term after $n$ = 1..10 samples 1.2, 1.4, \dots, 3.0 (deviation $4.4\times10^{-16}$); after a clamped (uncommitted) sample $v$ stays 2.0.", "PASS", ""),
    ("OMX.IT.13", "Controller model separate", r"Estimate 0.3~kg, true 0: first CT command at rest = $g(q_0)$ of a model with 0.3~kg ($-1.24019$, $-1.09055$, $-0.43297$~N\,m; difference 0). Plant payload 0~kg and plant energy identical with estimate 0 and 0.3.", "PASS", ""),
    ("OMX.IT.14", "Sensor model", r"10\,000 samples all on the 1.5340~mrad grid; mean 0.500010~rad (offset 0.0099~mrad, limit $\pm0.1$); std.\ 1.0883~mrad vs.\ 1.0937 ($-0.49$\,\%, limit $\pm3$\,\%). Ideal sensor returns the true values.", "PASS", ""),
    ("OMX.IT.15", "Determinism", r"S8, seed 1 twice: 20\,001 samples each, 0 differ in $t, q, \dot q, \tau$. Seed 2: 20\,000 samples differ in angle.", "PASS", ""),
    ("OMX.IT.16", "Non-finite state", r"Derivatives NaN from 0.5~s: stops at 0.5005~s (one step), reason \emph{NotFinite}, ``Durumda NaN veya sonsuz değer oluştu; adım boyunu küçültün.''; no sample after the stop; a new run after Reset runs 200 finite steps. The time is that of the run's last sample; the message carries no time.", "PASS", ""),
    ("OMX.IT.17", "Stops", r"S1 Earth: \emph{Floor} at 0.169~s. S6: ``\textbf{Eklem 3} sınırını aştı (t = 0,093 s).'' (joint 3, not joint 1). Logged samples outside the joint limits: S1 0/339, \textbf{S6 1/187} (15.1~mrad beyond).", "FAIL", "D-3"),
    ("OMX.IT.18", "Settings validation", r"6/6 rejected (link mass $-0.1$~kg, payload 0.6~kg, $h$ = 0, $h<0$, $T_s$ = 2.2~ms, $q_{0,2}$ = 2~rad) with a Turkish message naming the setting; the run in use unchanged. The entered value is quoted in 5 of 6 (not for the payload; the angle in degrees).", "PASS", ""),
    ("OMX.IT.19", "Cartesian path task", r"Application square: 80~mm side, centre (170, 0)~mm (60~mm at (200, 0)~mm is not a setting). Pen down: largest distance to the edges $8.4\times10^{-17}$~m ($\le10^{-6}$); corners passed within $5.8\times10^{-17}$~m; 2 pen-up moves rise 145.5 and 98.0~mm ($\ge 10$).", "PASS", ""),
    ("OMX.IT.20", "CSV format", r"tr-TR: 32 columns, each with its unit (\texttt{t\_s}, \texttt{q1\_rad}, \dots, \texttt{payload\_kg}); 201 rows for 201 samples; every cell a dot-decimal number, comma separator; identical to the en-US export.", "PASS", ""),
    ("OMX.IT.21", "Core without the window", r"Both core projects: 0 project and 0 package references, \texttt{net10.0}, no Windows Forms. The 21 OMX.IT tests run under \texttt{dotnet test} with a result each; \texttt{System.Windows.Forms} never loaded.", "PASS", ""),
]

AT = [
    ("OMX.AT.1", "Free fall on three planets", r"Floor at 169.0 / 295.0 / 515.5~ms on Earth / Mars / Moon (ref.\ 168.97 / 294.85 / 515.08; difference 0.03 / 0.15 / 0.42~ms, limit $\pm$2~ms); each stops with ``Takım noktası zemine çarptı (t = \dots)''. Web engine: identical frames.", "PASS", ""),
    ("OMX.AT.2", "Free fall without friction", r"Friction off: 181.0~ms Earth, 445.0~ms Moon (ref.\ 180.74 / 444.76); ratio 2.4586 vs.\ 2.4608 ($-0.09$\,\%, limit 1\,\%).", "PASS", ""),
    ("OMX.AT.3", "Free fall with a payload", r"0.5~kg: floor at 192.0~ms (ref.\ 191.85, $+0.15$~ms), later than 169.0~ms without payload. Web engine: identical frames.", "PASS", ""),
    ("OMX.AT.4", "Motor voltage step", r"12~V: 4.7300~rad/s at 1~s (ref.\ 4.730, 0.00\,\%), $q_1$ = 98.64$^\circ$ (ref.\ 98.6$^\circ$), 65\,\% at 9.1~ms. 6~V: 2.3564~rad/s (ref.\ 2.357, $-0.03$\,\%), $q_1 = -36.16^\circ$ (ref.\ $-36.2^\circ$). Other joints $\le 7.3^\circ$. Web engine: identical frames.", "PASS", ""),
    ("OMX.AT.5", "Torque saturation", r"S6: applied $\tau_1$ = 4.1~N\,m in all 187 samples; largest $|\tau|$ of every joint 4.1~N\,m. The run ends at 0.093~s at the joint~3 limit (D-3).", "PASS", ""),
    ("OMX.AT.6", "Euler and RK4 energy", r"$E_0$ = 0.7575~J. RK4 $8.6\times10^{-9}$~J ($<10^{-6}$); Euler $1.04\times10^{-2}$~J, rising at every step; both stop at 0.140~s (0.135--0.145).", "PASS", ""),
    ("OMX.AT.7", "Stiff voltage mode, step size", r"$h$ = 0.5~ms, Euler: \textbf{accepted} (core and web), runs to 1~s and ends ``Süre doldu.''; base 4.7235~rad/s, $q_1$ = 98.20$^\circ$, but wrist speed up to 11.8~rad/s (0.005 at 0.1~ms), $q_2$, $q_4$ off by 7.0$^\circ$, 5.1$^\circ$. $h$ = 0.1~ms: 12~V 4.7300~rad/s, 98.64$^\circ$; 6~V 2.3564~rad/s, $-36.16^\circ$ (meets AT.4).", "FAIL", "D-4"),
    ("OMX.AT.8", "Closed-loop tracking", r"S7, CT: largest joint error $1.68\times10^{-5}$~rad ($\le10^{-3}$); runs 10~s, ``Süre doldu.'' Web engine: identical frames.", "PASS", ""),
    ("OMX.AT.9", "Controller comparison", r"4 rows (PID, CT, STSMC, FF-STSMC) with all metrics, no stop note; CT largest error $1.68\times10^{-5}$~rad; table in 3.90~s (Debug build, limit 10~s); saved as CSV.", "PASS", ""),
    ("OMX.AT.10", "Over-estimated payload", r"Comparison: CT stops (``Takım noktası zemine çarptı (t = 0,423 s).''), PID 0.060, FF-STSMC 0.058~rad. CTC + STSMC alone: largest error 0.0412~rad ($\le 0.05$), no stop. Web engine: identical frames.", "PASS", ""),
    ("OMX.AT.11", "Encoder and noise", r"4 rows with chattering index (701, 4804, 464, 510~N\,m/s) and saturation time (0, 3.13, 0, 0~s). \textbf{The export has no measured-angle column}: 32 columns, $q_1..q_4$ are the true angles (0.02\,\% of $q_1$ on the grid).", "FAIL", "D-5"),
    ("OMX.AT.12", "Drawing a shape", r"Application square (80~mm, centre (170, 0)~mm), CT: 12\,800 pen-down samples, largest tool distance to the path 0.0016~mm ($\le$ 1~mm). Web engine: identical frames.", "PASS", ""),
    ("OMX.AT.13", "Writing text", r"Letter height 25~mm (fixed; document 40~mm). ITU: 6 strokes, 0.0016~mm; KON: 4 strokes, 0.0018~mm ($\le$ 1~mm); pen lifted between strokes. \emph{Readability: to be verified by demonstration.}", "DEMO", ""),
    ("OMX.AT.14", "Pick and place", r"Phases in order in both legs: uzanıyor, kavrıyor, kaldırıyor, taşıyor, indiriyor, bırakıyor, geri çekiliyor. Block: A $\to$ gripper $\to$ B (8.0~s) $\to$ gripper $\to$ A (15.4~s). Web engine: identical frames.", "PASS", ""),
    ("OMX.AT.15", "Invalid input", r"Edge values (payload 0/0.5~kg, $g$ 0/100, $h$ 50~ms, 600~s, $q_{0,1}=\pm180^\circ$, $T_s$ 50~ms) accepted; $q_{0,2}=100^\circ$, 0.6~kg, $T_s$ = 2.2~ms rejected with Turkish messages, run kept, no exception; the web server rejects the same. \emph{Units on screen: to be verified by demonstration (DM.4).}", "DEMO", ""),
    ("OMX.AT.16", "Signal export", r"S7: header with 32 signals and units, 20\,001 rows, comma separator, decimal point; en-US and tr-TR files identical (6\,917\,563 bytes). \emph{Save dialog, text editor and Turkish region: to be verified by demonstration (WinForms; the web has no CSV export).}", "DEMO", ""),
    ("OMX.AT.17", "Run control, playback speed", r"Form timer emulated: 1$\times$ ratio 1.0001; paused 5~s: 5.014~s twice; 0.25$\times$ 0.2499 ($-0.03$\,\%); 4$\times$ 4.0002 ($+0.01$\,\%), limit 2\,\%; after reset 1 sample, $t$ = 0. Web: 1$\times$ only (WEB.2).", "PASS", ""),
    ("OMX.AT.18", "Repeatability", r"S8 run and exported twice: 6\,772\,370 bytes each, SHA-256 \texttt{9a128e29\dots} both, identical byte for byte.", "PASS", ""),
]

DM = [
    ("OMX.DM.1", "3D arm and scene (S11)", r"Both. WinForms: centre card \emph{3B sahne} (ROBOTIS parts, gripper, table, spots A/B, block, tool trail; mouse turns and zooms) and \emph{Ayrıntılar $\to$ Yan görünüm (2B)}. Web: centre 3D panel (drag turns, wheel zooms, Izometrik/Ön/Yan/Üst) and the \emph{3B~|~2B} switch for the side and top views.", "SHOWN", ""),
    ("OMX.DM.2", "Plots during S7", r"WinForms: right card \emph{Canlı grafikler} (joint angles with dashed references, tracking error, tool position), hover cursor ``imleç $\cdot$ t = \dots''. Web: right column (angles and references, tracking error, torques, payload estimate) with hover values; the tool position is a readout tile there, not a plot, so the full check is shown in WinForms.", "SHOWN", ""),
    ("OMX.DM.3", "Status and readout (S11)", r"WinForms: status chip above the 3D scene (``CT $\cdot$ uzanıyor'' \dots) and the readout strip (tool position, shoulder error, shoulder torque, block). Web: tiles under the arm (tool x/y/z, largest error, phase, status) and the scene text in the 3D corner; shoulder error and torque as separate values only in WinForms.", "SHOWN", ""),
    ("OMX.DM.4", "Parameters with units, restore", r"WinForms: left card \emph{Deney ayarları}, page \emph{Kol} (PropertyGrid, unit in every name) and the button \emph{Varsayılana dön}. Web: parameter tabs with units; the web has no single restore action (defaults come from \texttt{GET defaults} on load), so the restore is shown in WinForms.", "SHOWN", ""),
    ("OMX.DM.5", "1366 $\times$ 768 window", r"Both. Web measured on 4 Dec: \texttt{scrollWidth} = \texttt{clientWidth} = 1366 (no horizontal scroll). WinForms: the main window set to 1366 $\times$ 768.", "SHOWN", ""),
    ("OMX.DM.6", "Turkish texts", r"Both: labels, status and error messages (e.g.\ AT.15, IT.18). WinForms also has an English option (title bar); it is shown in Turkish.", "SHOWN", ""),
]

IN = [
    ("OMX.IN.1", "Anti-windup", r"\texttt{PidController.Compute} keeps the candidate integral only while $|u| \le \tau_{max}$. \texttt{SuperTwistingTerm} computes a candidate $v$; \texttt{CommitUnclamped} commits it only when $|\tau| \le$ limit (STSMC, FF-STSMC, PS-STSMC). Same code in the web and WinForms cores.", "PASS", ""),
    ("OMX.IN.2", "Core independent of the UI", r"\texttt{RobotArm.Simulation.csproj} and \texttt{RobotArmLab.Core.csproj}: no project or package reference. Search of both cores for \texttt{System.Windows}, \texttt{Forms.}, \texttt{Timer}, \texttt{DateTime.}, \texttt{Stopwatch}, \texttt{TickCount}, \texttt{Thread.Sleep}, \texttt{Task.Delay}: 0 hits.", "PASS", ""),
    ("OMX.IN.3", "Comments and sizes", r"WinForms (Core 122 files, Forms 80; \texttt{*.Designer.cs} excluded): no violation. Web: \textbf{4 C\# files and 5 TypeScript files over 250 lines, 6 C\# methods over 40 lines}; 2 classes without a summary (\texttt{Checks}, 10 members; \texttt{Adapter}, 6 members). No English summary found. List in D-6.", "FAIL", "D-6"),
    ("OMX.IN.4", "Repository tags", r"\texttt{git tag -l} and \texttt{git ls-remote --tags origin}: \textbf{no tag}. Version 1.0 and the documents are not tagged.", "FAIL", "D-7"),
    ("OMX.IN.5", "SI units in the core", r"Core state and parameters are SI (names end in Rad, M, S, Kg, Nm), but \textbf{the core also uses display units}: tool error in mm (\texttt{ControlMetrics}, \texttt{ComparisonResult}, \texttt{ComparisonCsv}), collision bodies in mm (\texttt{ArmBody}), and Turkish messages built with ms, mm and $^\circ$ in 10 core files. List in D-8.", "FAIL", "D-8"),
    ("OMX.IN.6", "Language and framework", r"\texttt{RobotArmLab.Forms.csproj}: C\#, \texttt{net10.0-windows10.0.19041.0}, \texttt{UseWindowsForms} true (plus WPF for the 3D view); \texttt{RobotArmLab.Core}: \texttt{net10.0}. The web port (ASP.NET Core and React + TypeScript) is outside C.1 by design.", "PASS", ""),
    ("OMX.IN.7", "Test computer", r"Windows 11 Home Single Language 10.0.26300; Intel Core i7-11800H 2.30~GHz, 8 cores / 16 threads; 15.8~GB; .NET SDK 10.0.402 (runtime 10.0.13); Node 26.13.1. \textbf{Visual Studio 2026 is not installed} (only the installer; \texttt{vswhere} lists no instance).", "FAIL", "D-9"),
]

WEB = [
    ("WEB.1", "Equality with WinForms, 12 tasks", r"22 parameter sets, every task 0--11 at least once (fall; quintic with CT, STSMC, PS-STSMC; joint step; Cartesian; circle; A$\to$B; drawing star/text/freehand; basket $\times$2; box $\times$2; obstacle $\times$2; stack; jam $\times$2; door $\times$2): every frame equal in $t, q, \dot q$ (and $\tau$ in 7 sets), difference 0; phase and result text equal (stack: web adds the offset, a deliberate difference).", "PASS", "", DATE, BUILD),
    ("WEB.2", "30 s run", r"30.018~s from \texttt{StartSimulation} to \texttt{SimulationComplete} (limit $30\pm0.1$~s); 3001 frames, none skipped; first batch after 0.079~s.", "PASS", "", DATE, BUILD),
    ("WEB.3", "Batches per second", r"14.30 \texttt{FrameBatch}/s (429 batches: 428 $\times$ 7 + 1 $\times$ 5 frames; expected about 15). Pace (wall time minus time of the last frame): 0.004--0.042~s, mean 0.016~s (limit $<$ 0.1~s).", "PASS", "", DATE, BUILD),
    ("WEB.4", "Pause shift", r"Pause at 10~s, measured 1.996~s: 0 batches during it; end shifted by 2.015~s (run 32.015~s), 0.019~s more than the pause; pace after it 2.000--2.029~s. Live inputs shown in the next batch.", "PASS", "", DATE, BUILD),
    ("WEB.5", "Memory over 10 minutes", r"A$\to$B, 600~s, 3D view on (Chrome 158 headless, no GPU): after the 60~s buffer filled, JS heap 73.0--80.3~MB over 19 readings with no upward trend; DOM nodes 2182--2431; no console error. Taken from \texttt{docs/web\_olcumler.md}.", "PASS", "", "4 Dec 2026", OLD_BUILD),
    ("WEB.6", "3D frame rate", r"A$\to$B, 18~s, 2874 triangles: 28--31 frames/s while running, 24--30 while turning the view (drawing capped at 30~Hz). In the 10-minute run 13--20 frames/s once the buffer was full (observation O-1). Taken from \texttt{docs/web\_olcumler.md}.", "PASS", "", "4 Dec 2026", OLD_BUILD),
]
