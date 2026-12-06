r"""
OMX-TRP'nin sabit metni (İngilizce, OMX-TST ile aynı LaTeX biçimi). @@AD@@ yer tutucularını rapor_uret.py doldurur.
"""

PREAMBLE = r"""% SUPERSEDED by RAL-TRP 1.0 (docs/test_raporu/ral-test-report.tex, 6 December 2026). Kept for the record.
\documentclass[11pt,a4paper]{article}
\usepackage[utf8]{inputenc}
\usepackage[T1]{fontenc}
\usepackage{amsmath,amssymb}
\usepackage[a4paper,margin=2.0cm]{geometry}
\usepackage[table]{xcolor}
\usepackage{booktabs,tabularx,array,longtable}
\usepackage{enumitem}
\usepackage{fancyhdr}
\usepackage{titlesec}
\usepackage[hidelinks]{hyperref}

\setlist{nosep}
\setlength{\parindent}{0pt}
\setlength{\parskip}{5pt}
\renewcommand{\arraystretch}{1.2}
\titleformat{\section}{\Large\bfseries}{\thesection}{1em}{}
\titleformat{\subsection}{\large\bfseries}{\thesubsection}{1em}{}

\pagestyle{fancy}
\fancyhf{}
\lhead{\small OpenMANIPULATOR-X Virtual Lab $\bullet$ Test Report}
\rhead{\small OMX-TRP $\bullet$ version 1.0}
\cfoot{\small\thepage}
\renewcommand{\headrulewidth}{0.4pt}

\definecolor{hdr}{gray}{0.82}
\newcolumntype{L}[1]{>{\raggedright\arraybackslash}p{#1}}
\newcolumntype{Y}{>{\raggedright\arraybackslash}X}

% Defect entry: #1 code, #2 test, #3 measured, #4 files, #5 probable cause, #6 retest
\newcommand{\defect}[6]{%
\par\medskip\noindent
\begin{tabularx}{\linewidth}{@{}L{2.8cm}Y@{}}
\rowcolor{hdr}\textbf{#1} & #2 \\
\textbf{Measured} & #3 \\ \midrule[0.2pt]
\textbf{Run files} & #4 \\ \midrule[0.2pt]
\textbf{Probable cause} & #5 \\ \midrule[0.2pt]
\textbf{Retest} & #6 \\ \midrule[0.2pt]
\end{tabularx}\par}

"""

BODY = r"""\begin{document}

\noindent\fbox{\parbox{\dimexpr\linewidth-2\fboxsep-2\fboxrule}{\textbf{Superseded by RAL-TRP 1.0.} This report was
written for OMX-TST 1.0. The tests of RAL-TST 2.1 are reported in RAL-TRP 1.0
(\texttt{docs/test\_raporu/ral-test-report.tex}, 6 December 2026); this document is kept for the record.}}
\medskip

\begin{center}
{\large KON 445E $\bullet$ Integrated Software Solutions for Control and Visualization}\\[4pt]
{\huge\bfseries OpenMANIPULATOR-X Virtual Lab}\\[4pt]
{\LARGE Test Report}\\[4pt]
{\itshape Term project document, Team 4}
\end{center}

\vspace{4pt}
\begin{center}
\begin{tabular}{@{}L{3.8cm}L{11.8cm}@{}}
\toprule
Document & OMX-TRP, version 1.0 \\
Date & 5 December 2026 \\
Tests defined in & OMX-TST, version 1.0 (draft), \texttt{docs/test\_tanim/omx-test-definition.tex} \\
Build under test & Commit \texttt{1f6ad16e07959b9aaa881a009ed9aa023c2a1761} (branch \texttt{test-raporu}, merge of pull
                   request \#4). Marked \texttt{1f6ad16*} in the tables: the product code is that commit unchanged; the test code
                   of this report (Section~\ref{sec:repro}) was added on top and is not yet committed. No repository tag
                   exists (OMX.IN.4). \\
Test computer & Windows 11 Home Single Language, version 10.0.26300 (build 26300) \\
              & Intel Core i7-11800H at 2.30~GHz, 8 cores and 16 threads, 15.8~GB memory \\
              & .NET SDK 10.0.402, runtimes Microsoft.NETCore.App and Microsoft.AspNetCore.App 10.0.13 \\
              & Node.js 26.13.1, npm 11.20.0; Chrome 158 for the browser measurements \\
              & Visual Studio 2026: not installed (OMX.IN.7) \\
Prepared by & Team 4: H.\,A.~Yılmaz, Y.\,T.~Okutan, E.~Taşkın, Y.\,S.~Al, M.\,A.~Demetçiçek, M.~Yılmaz \\
\bottomrule
\end{tabular}
\end{center}

\section{Introduction}

\subsection{Purpose and scope}
This report runs every test defined in OMX-TST and records what was measured, in the form of Section~8 of that document:
one row per test with its date, build, measured values and result, followed by a defect entry for each failed test.
It covers the 21 integration tests, the 18 acceptance tests, the 6 demonstrations and the 7 inspections of OMX-TST, and in
an additional section the checks of the web version of the laboratory (Web port guide, Table~6). The application under
test exists in two forms in the repository: the Windows Forms laboratory (\texttt{legacy/updated-interface}) and its web
port (\texttt{src/}), whose simulation core is the same C\# code. Where a test runs on the core, it was also run on the web
engine with the same settings whenever the setting exists in the web contract; the two gave identical frames in every
such case.

\subsection{How the tests were run}
\begin{itemize}
  \item \textbf{Build.} \texttt{dotnet build RobotArm.slnx}: 0 warnings, 0 errors (\texttt{TreatWarningsAsErrors} is on in
        every project). The solution of OMX-TST, \texttt{lab/RobotArmLab.sln}, is now \texttt{RobotArm.slnx}; the WinForms
        solution is \texttt{legacy/updated-interface/RobotArmLab.sln}.
  \item \textbf{Integration tests.} Automated with xUnit in \texttt{tests/RobotArm.Simulation.Tests/Integration}, one test
        per row of OMX-TST, named after it (\texttt{OMX.IT.n}). The existing tests consulted for each row are listed in
        Appendix~\ref{app:existing}; where none matched the setup and the tolerance of OMX-TST a new test was written. The
        expected values and tolerances are those of OMX-TST, unchanged.
  \item \textbf{Acceptance tests.} OMX-TST plans them by hand in the application. Here an experiment runner
        (\texttt{tests/RobotArm.Simulation.Tests/Acceptance}, \texttt{[Trait("Category", "Acceptance")]}) runs the
        laboratory session that both user interfaces drive (\texttt{LabSession}) without a window: the scenario settings are
        written, \emph{Sıfırla} (Reset) is applied, and the run is advanced in 10~ms frames to its end. Signals are taken
        from the run, and every run is exported as CSV (OMX.F.18), as OMX-TST asks. Parts that can only be seen on the
        screen are marked \emph{by demonstration} with what is to be shown.
  \item \textbf{One command.} \texttt{dotnet test RobotArm.slnx} runs 326 tests (Debug build): 321 pass and 5 fail, the 5
        failed tests of this report (OMX.IT.3, IT.6, IT.17, AT.7, AT.11). The WinForms test project
        \texttt{legacy/updated-interface/RobotArmLab.Tests} was also run: 240 of 240 pass.
  \item \textbf{Timing.} OMX.AT.9 and AT.17 depend on the computer; their values are from the full run above
        (Debug build, all test projects in parallel). The web timing checks (WEB.2--4) were run alone.
\end{itemize}

\subsection{Results}
\textbf{Pass}: every criterion of the pass row holds. \textbf{Fail}: at least one criterion does not hold; the defect entry
of Section~\ref{sec:defects} gives the measured value and the probable cause. No tolerance of OMX-TST was widened and no
product code was changed to make a test pass. \textbf{By demonstration}: every measurable criterion holds, and a criterion
that can only be seen on the screen remains for the demonstration. \textbf{To be shown}: a demonstration of OMX-TST,
to be shown in the presentation.

\section{Summary}
\begin{center}
\begin{tabular}{@{}L{6.4cm}rrrr@{}}
\toprule
Section & Tests & Passed & Failed & By demonstration \\
\midrule
@@SUMMARY@@
\midrule
\textbf{Total} & \textbf{@@TOTAL@@} & \textbf{@@PASS@@} & \textbf{@@FAIL@@} & \textbf{@@DEMO@@} \\
\bottomrule
\end{tabular}
\end{center}
Failed: @@FAILED@@. Acceptance tests left for the demonstration: @@DEMOLIST@@; the six demonstrations are shown in the
presentation. Of the 9 failures, three come from the expected values or the setup of OMX-TST rather than from the
behaviour of the application (D-1, D-2, and the joint named in D-3); they are reported as failures because the pass rows
are not met as written.

\section{Integration tests}
Expected values, tolerances and sources as in Table~2 of OMX-TST. The reference values of OMX.IT.3 come from the team's
prototype \texttt{reference/arm\_reference.py}, run by \texttt{reference/it3\_reference.py} at the states of
\texttt{test\_vectors.json}.

@@IT@@

\section{Acceptance tests}
Reference values from OMX-TST. ``Web engine: identical frames'' means that \texttt{RobotArmEngine} with the same
settings gave every 10~ms frame equal to this run in $t$, $q$, $\dot q$ and $\tau$. Scenario details that the application
does not offer as settings were replaced by the application's own values, and this is stated in the row (S9, S10).
Scenario S11 and the closed-loop scenarios use the default controller of the laboratory, computed torque (CT).

@@AT@@

\section{Demonstrations}
Each row names the version and the screen where the demonstration is to be seen; the result is left for the
presentation.

@@DM@@

\section{Inspections}
Read with \texttt{docs/test\_raporu/araclar/inceleme.py} (file and method lengths, summary comments, use of the clock and
of display units) and by hand (project files, anti-windup code, tags). A method's length is counted from its opening to
its closing brace; \texttt{*.Designer.cs} files are generated and excluded; tests are not part of the inspected source. A
summary counts as English when it has no Turkish letter and at least two common English words.

@@IN@@

\section{Web version}
Checks of the web port guide, Table~6 (steps 2 and 4) and of the team's own measurements. Expected: the web engine gives
the same run as WinForms digit for digit; a 30~s run arrives within 0.1~s of 30~s of wall time; about 15 messages per second
with a pace under 0.1~s; a pause shifts the end by its own length; memory stops growing over a ten-minute run once the
buffer is full. WEB.1--4 were measured again on the build under test (the hub's pacing code changed after the earlier
measurements). WEB.5--6 are browser measurements of 4 December on the build \texttt{0aac306}; the page has changed since
then only by the removal of the playback-speed controls, which touches neither the 3D view nor the frame buffer, so they
were not repeated.

@@WEB@@

\section{Defect entries}\label{sec:defects}
The run files are in \texttt{docs/test\_raporu/hata\_csv}; every test rewrites its runs to
\texttt{tests/RobotArm.Simulation.Tests/bin/Debug/net10.0/omx/csv} and its measured values to \texttt{.../omx/<code>.txt}.
After a fix, the test is run again together with every test that verifies the same requirement (OMX-TST, Section~2.4).

\defect{D-1}{OMX.IT.3 Dynamic model against the prototype (OMX.F.1, F.7)}
{Relative error of $\ddot q$ $4.4\times10^{-9}$ against the limit $10^{-9}$; $M$ ($2.0\times10^{-16}$) and $c+g$
($5.2\times10^{-10}$) are within the limit. The largest errors are at the moving states (free-motion start and its
reference states).}
{Reference data \texttt{tests/RobotArm.Simulation.Tests/Integration/it3\_reference.json} (no run).}
{The reference value, not the model. The prototype computes $c(q,\dot q)$ from central differences of $M(q)$ with a step
of $10^{-6}$; its own $\ddot q$ changes by $3.9\times10^{-9}$ (relative) when that step is $10^{-5}$ instead, the size of
the measured difference. The C\# model uses the analytic $\partial M/\partial q$ (checked against differences by the
existing \texttt{DynamicsTests}). The limit of $10^{-9}$ is finer than the prototype's accuracy for $\ddot q$.}
{Generate the reference with an analytic or complex-step derivative of $M$ (or have the reviewer accept the limit), then
run IT.3, IT.4, AT.1, AT.2 and AT.3 again.}

\defect{D-2}{OMX.IT.6 Order of the solvers (OMX.F.3, P.2)}
{Error ratio of RK4 for $h$ = 0.5 $\to$ 0.25~ms: 20.13 (limit 12.8--19.2); Dormand--Prince: largest
$|e_i|/(a_{tol}+r_{tol}|x_i|)$ = 1.005 (limit 1). Euler 2.000 and Heun 3.899 pass.}
{None (states at 0.1~s are in \texttt{.../omx/OMX.IT.6.txt}).}
{The Coulomb friction is smoothed as $f_c\tanh(\dot q/\omega_s)$ with $\omega_s$ = 0.1~rad/s, which is very steep around
$\dot q = 0$, where the base and wrist start. At $h$ = 0.5~ms RK4 is not yet in its asymptotic range: the ratio is 19.62,
20.13, 17.94 and 16.87 for $h$ = 1, 0.5, 0.25 and 0.125~ms, and 15.73 at 0.5~ms with friction off. Dormand--Prince
controls the local error of each step; the global error after 0.1~s is 0.5\,\% above that bound with friction and far
below it without.}
{Run IT.6, IT.5, AT.6 and AT.7 again after any change to the friction model or to the step used in IT.6.}

\defect{D-3}{OMX.IT.17 Stops (OMX.F.9)}
{S6 stops with ``Eklem 3 sınırını aştı (t = 0,093 s).'' instead of naming joint~1; 1 of 187 logged samples of S6 lies
15.1~mrad beyond the joint-3 limit. S1 stops at the floor as expected.}
{\texttt{hata\_csv/OMX.IT.17\_S6.csv} (last row).}
{(1) With 4.1~N\,m the base spins up fast and the centrifugal coupling throws the elbow to its 1.4~rad limit at 0.093~s,
long before joint~1 can reach $+180^\circ$; OMX-TST expected joint~1. (2) \texttt{OpenLoopSimulator.Step} checks the
limits after the step and still adds the sample of that step to the log, so the stopping sample is outside the limit.}
{After a fix of the logging (or of the expected joint in OMX-TST), run IT.16, IT.17, AT.1, AT.5 and AT.7 again.}

\defect{D-4}{OMX.AT.7 Stiff voltage mode and the step size (OMX.F.3, F.9)}
{Voltage mode with forward Euler and $h$ = 0.5~ms is accepted by the core and by the web contract and runs to 1~s,
ending ``Süre doldu.''. The base result looks right (4.7235~rad/s, 98.20$^\circ$), but the wrist oscillates at up to
11.8~rad/s (0.005~rad/s at $h$ = 0.1~ms) and $q_2$, $q_4$ end 7.0$^\circ$ and 5.1$^\circ$ away from the 0.1~ms run: a
wrong result shown as valid. At 0.1~ms both voltages meet AT.4.}
{\texttt{hata\_csv/OMX.AT.7\_Euler\_0.5ms.csv}}
{The step limit $h \le 0.2$~ms exists only for the closed-loop motor actuator (\texttt{ClosedLoopValidator}); open-loop
voltage mode has none. With $h|\lambda| \approx 2.8 > 2$ Euler is unstable on the wrist, but the 4.1~N\,m saturation
bounds the oscillation, so no non-finite state and no joint limit occur and the run is not stopped.}
{Run AT.7, AT.4, IT.5, IT.6 and IT.16 again after a fix.}

\defect{D-5}{OMX.AT.11 Encoder and measurement noise (OMX.F.13)}
{The comparison has all four rows with chattering index and saturation time, but the CSV export has no measured-angle
column: its 32 columns hold the true plant angles $q_1..q_4$ (0.02\,\% of the $q_1$ values lie on the 1.534~mrad grid).}
{\texttt{hata\_csv/OMX.AT.11\_CT\_first\_0.1s.csv} (header and the first 0.1~s of the 6.8~MB export),
\texttt{hata\_csv/OMX.AT.11\_comparison.csv}.}
{\texttt{SimulationSample} and \texttt{CsvExporter} do not carry the sensor output; the quantised, noisy angles exist only
inside \texttt{ClosedLoopSimulator}. The sensor itself quantises correctly (OMX.IT.14).}
{Run AT.11, IT.14, IT.20 and AT.16 again after a fix.}

\defect{D-6}{OMX.IN.3 Comments and sizes (OMX.Q.2)}
{Files over 250 lines: \texttt{src/RobotArm.Simulation/RobotArmEngine.Scene.cs} 425, \texttt{TaskSettings.cs} 310,
\texttt{RobotArmParameters.cs} 292, \texttt{Session/StackState.cs} 269; \texttt{src/RobotArm.Web/src/components/animation/scene3d/sceneBuilder.ts} 520,
\texttt{scene3d/renderer.ts} 381, \texttt{animation/ArmView3D.tsx} 338, \texttt{types/robotArm.ts} 323,
\texttt{params/ParameterPanel.tsx} 312. Methods over 40 lines: \texttt{SessionBuilder.Task} 64,
\texttt{TaskSettings.Problems} 58, \texttt{RunSession.RunLoopAsync} (Api) 49, \texttt{RobotArmEngine.Snapshot} 43,
\texttt{RobotArmParameters.CheckRun} 41, \texttt{SessionBuilder.Gains} 41. Without a summary: \texttt{internal static class
Checks} and its 10 public methods (\texttt{src/RobotArm.Simulation/Checks.cs}), \texttt{private class Adapter} and its 6
members (\texttt{src/RobotArm.Api/Engine/ISimulationEngine.cs}). The WinForms Core and Forms have no violation.}
{\texttt{docs/test\_raporu/araclar/inceleme.json}}
{All are in the web port (contract, 3D scene, hub and page), which grew in its last stage without these files being
split; the WinForms code was written under the rule.}
{Run IN.3 (\texttt{inceleme.py}) again after the files are split.}

\defect{D-7}{OMX.IN.4 Repository tags (OMX.Q.4)}
{No tag in the local repository or on \texttt{origin}.}
{--}
{Version 1.0 has not been released; the tag is to be set on the accepted build.}
{Run IN.4 again after tagging; the tests of the tagged build are to be run again on it.}

\defect{D-8}{OMX.IN.5 SI units in the core (OMX.C.2)}
{Display units in the core: tool error in millimetres (\texttt{Session/ControlMetrics.cs}: \texttt{MaxToolErrorMm},
\texttt{FinalToolErrorMm}, \texttt{ToolErrorMm}; \texttt{ControllerComparison.ToolErrorMm};
\texttt{ComparisonCsv}: \texttt{max\_tool\_mm}, \texttt{final\_tool\_mm}); collision parts in millimetres
(\texttt{Collision/ArmBody.cs}); Turkish messages formatted with ms, mm, mm/s or $^\circ$ in
\texttt{SettingsValidator}, \texttt{ClosedLoopValidator}, \texttt{TaskFeasibility}, \texttt{TaskFeasibility.Load},
\texttt{DoorTask}, \texttt{DoorTask.Status}, \texttt{CircleTask}, \texttt{StackState}, \texttt{PresentationScript} and
\texttt{RobotArmEngine.Scene}. The same files exist in the WinForms core.}
{\texttt{docs/test\_raporu/araclar/inceleme.json} (key \texttt{IN.5 core})}
{The status and error messages are written in the core so that both user interfaces show the same Turkish text; the
comparison metrics were written for the table of the form.}
{Run IN.5 again; after moving the conversions, run AT.9--AT.11, AT.15, IT.18 and WEB.1 again.}

\defect{D-9}{OMX.IN.7 Test computer (OMX.C.3)}
{Windows 11 as required, but Visual Studio 2026 is not installed; the tests were run with the .NET SDK command line.}
{--}
{The test computer is not the reference computer of OMX.C.3.}
{Install Visual Studio 2026 or run the report on the reference computer, then record it in IN.7.}

\section{Observations}
These are not failures of a pass row but were seen while testing.
\begin{itemize}
  \item[O-1] \textbf{3D frame rate in long runs.} In the ten-minute browser run the 3D view drew 13--20 frames/s once the
        60~s buffer was full, against 28--31 in the first 18~s; the larger plots are the suspected cause (not measured with
        the plots hidden; no GPU).
  \item[O-2] \textbf{Messages.} The payload message does not quote the entered value (``Yük kütlesi en çok 0,5 kg
        olabilir''); the non-finite-state message carries no time (IT.16). The web server's messages quote the value.
  \item[O-3] \textbf{Scenario settings that do not exist.} The square of S9 is 80~mm at (170, 0)~mm and the letters of
        S10 are 25~mm high in the application; OMX-TST's 60~mm at (200, 0)~mm and 40~mm cannot be set.
  \item[O-4] \textbf{Web version.} It has no CSV export, no controller comparison, no playback speed (removed on the
        instructor's request, 1$\times$ only), no single restore-defaults action and no tool-position plot; AT.9, AT.11,
        AT.16, AT.17, DM.2 and DM.4 are therefore shown in WinForms.
  \item[O-5] \textbf{Release build.} OMX-TST asks for the Release build; \texttt{dotnet test} ran the Debug build. The only
        time-limited test, AT.9, passed in Debug (3.90~s of 10~s).
\end{itemize}

\appendix
\section{Existing automated tests consulted}\label{app:existing}
The WinForms test project (\texttt{legacy/updated-interface/RobotArmLab.Tests}, 240 of 240 pass) and the web test projects
were searched for each integration test. A new test was written for every row, because no existing test had the setup and
tolerance of OMX-TST; the closest existing tests are listed with the difference.

\begin{longtable}{@{}L{1.6cm}L{7.4cm}L{7.0cm}@{}}
\rowcolor{hdr}\textbf{Num.} & \textbf{Closest existing test} & \textbf{Difference to OMX-TST} \\
\endhead
IT.1 & \texttt{KinematicsTests.ForwardKinematicsMatchesTestVectors} & no check of $q = 0$ against the analysis \\
IT.2 & \texttt{KinematicsTests.InverseThenForwardRoundTripOn200RandomReachableTargets}, \texttt{UnreachableTargetFailsWithReasonAndNoNaN} & seed 1 instead of 445; target at 1.0~m instead of 0.5~m \\
IT.3 & \texttt{DynamicsTests.MassMatrixAndGravityMatchTestVectors} & $M$ and $g$ only, Earth only, no 0.3~kg, no $c$ or $\ddot q$ \\
IT.4 & \texttt{DynamicsTests.MassMatrixIsSymmetricPositiveDefinite}, \texttt{GravityIsGradientOfPotentialEnergy} & other seeds, 100 poses for $g$, absolute limit; no equilibrium run \\
IT.5 & \texttt{LabScenarioTests.EulerAtFiveMillisecondsDriftsInEnergyAndRk4DoesNot} & Euler checked in a range, not for rising energy \\
IT.6 & \texttt{SolverTests.HalvingTheStepDividesTheErrorBy2ToThePower}, \texttt{DormandPrinceMeetsItsTolerance} & scalar test equations, not scenario S1 \\
IT.7 & \texttt{MotorTests}, \texttt{ClosedLoopPartsTests.MotorVoltageForInvertsMotorTorque} & $\pm$2\,\% and $\pm$5\,\% bands instead of the stated values \\
IT.8 & \texttt{OpenLoopTests.TorqueInputIsSaturatedAndStepStartsAtT0}, \texttt{LabScenarioTests.TorqueInputAboveTheLimitIsShownSaturated} & open-loop input, no test-double controller \\
IT.9 & \texttt{ClosedLoopTests.TorqueCommandIsHeldForOneSamplePeriod}, \texttt{ClosedLoopSessionTests.SamplePeriodMustBeAMultipleOfTheSolverStep} & no count of calls over 1~s \\
IT.10 & none & -- \\
IT.11 & \texttt{ClosedLoopTests.QuinticIsTrackedWithExactModel}, \texttt{ClosedLoopScenarioTests.C1\_ExactModelAllControllersTrack} & other duration and limit \\
IT.12 & none (only through the controllers) & -- \\
IT.13 & \texttt{ClosedLoopSessionTests.ModelMismatchComesOnlyFromTheEstimatedPayload} & checks the behaviour, not the two models \\
IT.14 & \texttt{ClosedLoopPartsTests.EncoderQuantisesAndDifferencesAndIsRepeatable} & no mean and standard deviation \\
IT.15 & \texttt{LabSessionTests.ResetReproducesIdenticalRuns}, \texttt{MetricsAndComparisonTests.CompareControllersIsDeterministicAndLeavesTheSessionAlone} & open loop, no seed 2 \\
IT.16 & none & -- \\
IT.17 & \texttt{OpenLoopTests.ZeroInputUnderEarthGravityFallsAndStopsWithReason}, \texttt{LabSessionTests.RunEndsAtTheDurationOrAtTheFloor} & no S6, no check of logged states \\
IT.18 & \texttt{LabSessionTests.InvalidSettingsGiveTurkishErrorsAndDoNotThrow} & no payload 0.6~kg and no $T_s$ case \\
IT.19 & \texttt{DrawingTests.PenIsDownOnlyWhileDrawingAndSquareCornersAreVisited} & no distance to the edges, no pen lift height \\
IT.20 & \texttt{LabSessionTests.CsvHasHeaderAndDotDecimalsUnderTurkishCulture} & header not checked for units in every column \\
IT.21 & \texttt{ParametersTests} (the web core references only \texttt{System.*} assemblies) & no check of the project files or of the window \\
\end{longtable}

\section{Reproducing this report}\label{sec:repro}
Test code added for this report (not yet committed): \texttt{tests/RobotArm.Simulation.Tests/Integration} (21 tests and the
prototype data), \texttt{.../Acceptance} (experiment runner and 18 tests), \texttt{.../Web/WebEqualityTests.cs} (joint
step and Cartesian target against WinForms), \texttt{reference/it3\_reference.py}, and
\texttt{docs/test\_raporu/araclar} (inspection script, report data and generator).
\begin{itemize}
  \item \texttt{dotnet build RobotArm.slnx} and \texttt{dotnet test RobotArm.slnx --logger trx}
  \item \texttt{dotnet test tests/RobotArm.Simulation.Tests --filter "Category=Integration|Category=Acceptance|Category=Web"}
  \item \texttt{dotnet test tests/RobotArm.Api.Tests --filter Category=Slow --logger "console;verbosity=detailed"} (WEB.2--4)
  \item \texttt{dotnet test tests/RobotArm.Simulation.Tests --filter FullyQualifiedName\textasciitilde EqualityTests} (WEB.1)
  \item \texttt{dotnet test legacy/updated-interface/RobotArmLab.Tests}
  \item \texttt{python -I reference/it3\_reference.py tests/RobotArm.Simulation.Tests/Integration/it3\_reference.json}
  \item \texttt{python -I docs/test\_raporu/araclar/inceleme.py docs/test\_raporu/araclar/inceleme.json}
  \item \texttt{python -I docs/test\_raporu/araclar/rapor\_uret.py <folder of the trx files>} writes this file and
        \texttt{sonuclar.csv}, after checking every automated result against the trx files.
\end{itemize}

\end{document}
"""
