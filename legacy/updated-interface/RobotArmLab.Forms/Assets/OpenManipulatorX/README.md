# OpenMANIPULATOR-X parça modelleri

Bu klasördeki STL dosyaları ROBOTIS'in açık kaynak `open_manipulator` deposundan alınmıştır:
https://github.com/ROBOTIS-GIT/open_manipulator (dal `main`, klasör
`open_manipulator_description/meshes/open_manipulator_x/`).

Lisans: Apache License 2.0 (tam metin `LICENSE.txt`). Telif: ROBOTIS CO., LTD. Dosyalar değiştirilmeden kullanılmıştır.

Birimler milimetredir (URDF'teki `scale="0.001 0.001 0.001"`). Her parçanın hangi eklem çerçevesine ve hangi
kaymayla oturduğu URDF'ten (`open_manipulator_x.urdf`) alınmıştır; bkz. `ArmModel3D.cs`.

| Dosya | Uzuv | Çerçeve | Kayma (m) |
|---|---|---|---|
| link1.stl | taban (sabit) | taban | (−0,012; 0; 0) |
| link2.stl | uzuv 1 (q1) | taban dönüşü | (0; 0; 0,019) |
| link3.stl | uzuv 2 (q2) | omuz | 0 |
| link4.stl | uzuv 3 (q3) | dirsek | 0 |
| link5.stl | uzuv 4 (q4) | bilek | 0 |
| gripper_left_palm.stl / gripper_right_palm.stl | parmaklar | bilek | (0,0817; ±0,021; 0) + açıklık |
