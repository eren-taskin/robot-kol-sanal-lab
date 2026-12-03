# Robot Arm Virtual Lab (Robot Kol Sanal Laboratuvarı)

KON 445E dersi projesi: dört eklemli robot kol (OpenMANIPULATOR-X tipi) için sanal laboratuvar.

**Ekip:** Hasan Ata Yılmaz, Yusuf Taha Okutan, Eren Taşkın, Yavuz Selim Al, Muhammed Alper Demetçiçek, Merve Yılmaz

## Klasörler

| Klasör | İçerik |
|---|---|
| `src/` | Web sürümü burada hazırlanıyor (çözüm dosyası: `RobotArm.slnx`). Henüz eklenmedi. |
| `legacy/updated-interface/` | Son WinForms sürümü. Web çekirdeğinin kaynağı ve eşitlik testinin referansı; **değiştirilmez**. |
| `legacy/reference/` | WinForms testlerinin okuduğu `test_vectors.json` kopyası (proje dosyası bu yolu bekler). |
| `reference/` | Bağımsız Python referans modeli ve test vektörleri. |
| `docs/` | Ders kılavuzu: [web-port-guide.pdf](docs/web-port-guide.pdf). |

## Son WinForms sürümünü çalıştırma

Windows ve .NET 10 SDK gerekir. Deponun kökünde:

```
dotnet build legacy/updated-interface/RobotArmLab.sln
dotnet test legacy/updated-interface/RobotArmLab.sln
dotnet run --project legacy/updated-interface/RobotArmLab.Forms
```

Visual Studio ile: `legacy/updated-interface/RobotArmLab.sln`. Ayrıntılar: [legacy/updated-interface/README.md](legacy/updated-interface/README.md).
