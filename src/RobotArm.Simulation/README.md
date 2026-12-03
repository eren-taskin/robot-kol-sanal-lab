# RobotArm.Simulation

Sınıf kütüphanesi (net10.0): parametreler, kare, motor ve taşınacak çekirdek. Hiçbir projeye ve pakete başvurmaz (WEB.S.2).

- Sözleşme tipleri (`RobotArmParameters`, `Frame`, `RunResult`, enum'lar) `docs/web_sozlesme.md` ile birlikte değişir.
- `Contract/TaskKind.cs` eski `Session.TaskKind` ile aynı addadır ve bu yüzden ayrı ad alanındadır; kök ad alanına taşımayın.
- `RobotArmEngine.Fake.cs` geçici sahte motordur; gerçek çekirdek bağlanınca silinir.
- Çekirdeği taşırken `legacy/updated-interface/RobotArmLab.Core` altındaki dosyalar klasörleriyle kopyalanır ve yalnız `RobotArmLab.Core` ad alanı öneki `RobotArm.Simulation` olur.

**Sorumlu:** Eren
