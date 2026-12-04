# RobotArm.Simulation

Sınıf kütüphanesi (net10.0): parametreler, kare, motor ve WinForms çekirdeği. Hiçbir projeye ve pakete başvurmaz (WEB.S.2).

- Sözleşme tipleri (`RobotArmParameters`, `Frame`, `RunResult`, enum'lar) `docs/web_sozlesme.md` ile birlikte değişir.
- `Contract/TaskKind.cs` eski `Session.TaskKind` ile aynı addadır ve bu yüzden ayrı ad alanındadır; kök ad alanına taşımayın.
- Motor gerçek çekirdekle çalışır (`RobotArmEngine.Core.cs`, `RobotArmEngine.Scene.cs`, `SessionBuilder.cs`, `CoreRules.cs`); sahte motor silindi. On iki görevin hepsi çalışır.
- Çekirdek klasörleri (Model, Kinematics, Dynamics, Motor, Numerics, Solvers, Controllers, Simulation, Session, Tasks, Collision) `legacy/updated-interface/RobotArmLab.Core`'dan kopyalandı; yalnız ad alanı öneki değişti. Tek istisna `Simulation/ClosedLoopSimulator.cs` (partial, iki alanın readonly'si); canlı girişler `*.Live.cs` ve `LabSession.Web.cs` dosyalarındadır. Ayrıntı: [ilerleme](../../docs/web_ilerleme.md).

**Sorumlu:** Eren
