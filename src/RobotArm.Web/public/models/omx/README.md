# OpenMANIPULATOR-X parça modelleri (sadeleştirilmiş)

Kaynak: ROBOTIS'in açık kaynak `open_manipulator` deposu (`open_manipulator_description/meshes/open_manipulator_x/`),
WinForms sürümündeki `legacy/updated-interface/RobotArmLab.Forms/Assets/OpenManipulatorX/*.stl`.
Lisans: Apache License 2.0 (`LICENSE.txt`). Telif: ROBOTIS CO., LTD.

**Değiştirilmiş dosyalardır.** `tools/mesh/simplify-omx.mjs` STL'leri köşe kümelemeyle toplam en çok 3000 üçgene
indirdi (görevin sınırı 4000; 3000 ölçülen kare hızı için; ortalama sapma ≈ 1,1 mm) ve mm'yi m'ye çevirdi. Her
`<parça>.json`: `vertices` (x, y, z, m; parçanın kendi çerçevesinde) ve `triangles` (köşe indisleri, dış yüz saat yönünün tersine). `parts.json` her parçanın bağlı olduğu uzuv çerçevesini (`frame`,
sözleşmedeki `linkFrames` sırası; −1 sabit taban), URDF kaymasını (`offsetM`), parmak yönünü (`finger`) ve rengini yazar
(WinForms `ArmModel3D`). Yeniden üretmek için depo kökünden: `node tools/mesh/simplify-omx.mjs`.
