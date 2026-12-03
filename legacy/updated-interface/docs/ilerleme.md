# İlerleme

Bu dosya uzun işlerin durumunu tutar: ne bitti, ne kaldı, hangi karar bekleniyor. Her büyük adımdan sonra güncellenir.

## İş 1: çarpışma düzeltmeleri (bitti)

- Çarpışma modeli (`RobotArmLab.Core/Collision`), güvenli yükseklikler (`Tasks/SafeHeight.cs`), bütün görev
  yollarının düzeltmesi, canlı denetim, "Görevden yük bilgisi (yalnız test)" ayarı: bitti.
- RAL.IT.29 testleri (`CollisionClearanceTests.cs`, 13 test) geçiyor. Belge: `docs/carpisma_denetimi.md`.
- İki eski testin beklentisi kullanıcının onayıyla değişti:
  1. `LiveReadoutTests.CarriedBlockSitsBetweenTheFingersAndStatusShowsPhase`: 17,5 mm yerine 18,5 mm (kavrama
     yüksekliği 31 mm oldu). Kavrama yüksekliğinden hesaplanan değer.
  2. `JamPackingTests.ControllerPacksAllFourJarsIntoTheirCellsWithoutTouchingTheCrate(PdGravity)`: PD+G kavanozu
     kavrarken banda 5,1 mm basıyor. Test: koliye ve kavanozlara çarpma yok, PD+G'nin banda basması kayıtta görünüyor
     (PD+G'nin bilinen sınırı; eşik değişmedi).

## İş 2: PS-STSMC için genişletilmiş karşılaştırma (bitti)

Adımlar:

1. [x] Deney altyapısı (test projesinde, `Category=Experiment`, ortam değişkeniyle açılır).
2. [x] Model hatası için deney ayarı (kontrolcünün modelinde kütle ve sürtünme çarpanı; varsayılan 1).
3. [x] Senaryolar A–E ve ölçütler.
4. [x] Koşular, `docs/karsilastirma_genis.md` ve `.csv`.
5. [x] Eski 12 deneyden en az üçünün yeniden koşusu ve farklar.
6. [x] README: deneyin nasıl çalıştırılacağı.
7. [x] Karşılaştır sayfasına A–E grup seçimi: kısa sürmediği için yalnız öneri (`docs/karsilastirma_genis.md` sonunda).
8. [x] `dotnet test` (deney sınıfı hariç).

Dosyalar: `RobotArmLab.Tests/Experiments/` (ExperimentRow, ExperimentRunner, TaskOutcome, WideScenarios,
ExperimentReport, WideComparisonExperiment). Core'a eklenen tek şey `ClosedLoopSettings.ModelMassScale` ve
`ModelFrictionScale` (varsayılan 1) ile `ClosedLoopBuilder.ModelParameters`; `ControllerKind` kendi dosyasına taşındı.
Çalıştırma: `$env:RAL_EXPERIMENT=1; dotnet test RobotArmLab.Tests --filter Category=Experiment`.

Reçel paketleme (≈ 44 s) onaylandı; A ve D gruplarının reçel satırları koşuldu (toplam 349 koşu, ≈ 4,3 dk).

Sonuç: 321 koşu (≈ 2,8 dk). `docs/karsilastirma_genis.md` (tablolar, bulgular, eski deneylerle fark) ve
`docs/karsilastirma_genis.csv`. Eski beş deney aynen tuttu; al-bırak yol değişikliği yüzünden biraz farklı.
Deney sırasında bulunan hata: model hatası çarpanları PS-STSMC'ye ulaşmıyordu (kurucu gerçek parametreleri
alıyordu); düzeltildi, varsayılanda davranış aynı.

