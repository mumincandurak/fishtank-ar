# CLAUDE.md — Fish-tank AR (CSE 462/562 Term Project)

Bu dosya Claude Code için kalıcı proje bağlamıdır. Her oturumda önce bunu oku.

**Kullanıcı "nerede kalmıştık" derse:** `docs/NEREDE_KALDIK.md` dosyasını oku ve sıradaki adımları ona söyle. Adımlar bittikçe o dosyayı güncelle.

## Proje
"Screen as a Window to a Virtual World" (fish-tank VR). Sabit bir monitör, sanal bir 3D dünyaya açılan pencere gibi davranır. Elde tutulan kamera (iPhone, Continuity Camera) göz rolündedir. Çıktı: kameranın videosu; monitör bölgesi, o kamera konumundan doğru geometriyle render edilmiş sanal dünya ile değiştirilir.
Teslim: **8 Ocak 2027**. Ödev metni: `docs/CSE_462_562_Project.pdf` (varsa).

## Kullanıcı ve çalışma şekli
- Kullanıcı: Mümincan (bilgisayar mühendisliği son sınıf). Türkçe konuş.
- Kodu sen yazıyorsun, ama **her önemli parçadan sonra ne yaptığını ve nedenini 2–4 cümleyle Türkçe anlat** (kullanıcı canlı demoda ve raporda bunları savunacak). Matematikte formülü ve işaret seçimlerini açıkla.
- Kod yorumları İngilizce, kısa.
- Unity'de Play'e kullanıcı basar ve sonucu sana söyler/ekran görüntüsü atar. Sen derleme hatalarını `~/Library/Logs/Unity/Editor.log` dosyasından okuyabilirsin (Unity açıkken script değişince otomatik derlenir).
- Unity'yi kullanıcı Terminal'den `fishtank` alias'ı ile açar (Hub'dan açınca macOS kamera izni çalışmıyor). Unity açıkken batchmode çalıştırma (proje kilitli olur).

## Ortam
- macOS (Apple Silicon, MacBook Pro M5 Pro), **Unity 6.7 LTS (6000.7.0f1)**, **Built-in Render Pipeline**.
- **OpenCV for Unity 3.0.5 (Enox) – deneme sürümü**: `Assets/OpenCVForUnity/`. **Bu klasöre asla dokunma, değiştirme.** API, OpenCV Java API'sinin klonudur (`OpenCVForUnity.CoreModule.Mat`, `ObjdetectModule.ArucoDetector` vb.). Bu sürüm OpenCV 5 düzeninde: solvePnP, projectPoints, Rodrigues **`GeometryModule.Geometry`** içinde (`Calib3d` değil), marker sabitleri `Objdetect` içinde. Doğru kullanım için örneklere bak: `Assets/OpenCVForUnity/Examples/MainModules/objdetect/ArUcoExample/ArUcoExample.cs`, `ArUcoCameraCalibrationExample.cs`, `CameraParameters.cs`.
- Deneme sürümü giriş görüntüsüne "OpenCV for Unity" filigranı çiziyor; ileride paralı sürüm alınabilir. Kod bundan bağımsız olmalı.
- Kamera kaynağı: `MultiSourceToMatHelper` + `WebCamTextureToMatHelper`, cihaz adı **"Mümincan Kamerası"**, 1280×720, 30 fps. Örnek sahnelerde çalışan kurulum: `ArUcoExample_Built-in.unity`. Görüntü **aynasız** olmalı (aynalama geometriyi ve marker kodunu bozar). macOS iPhone'u bazen "ön kamera" bildirir ve paket görüntüyü aynalar; `WebcamFrameSource` bunu görünce `FlipHorizontal`'ı açıp geri alır.
- **Kamera kalibrasyonu yapıldı** (iPhone, 1280×720, 16 kare, satranç tahtası 5×7 iç köşe, 29 mm):
  `Calibration/camera_parameters1280x720/camera_parameters1280x720.xml` (`CameraParameters` XML formatı; K satır-öncelikli 9 double, dist 5 double).
  RMS = 0.287 px. fx=1638.79, fy=1634.06, cx=643.14, cy=338.58; dist = [-0.0701, 0.7812, 0.00085, 0.00044, -1.2433].
- Pencere (monitör): **Evertouch taşınabilir ekran, masaya YATAY yatırılmış**, sert bir tabana bantlı. 4 ArUco marker (**DICT_4X4_50, ID 0–3, kenar 40 mm**) tabana, ekranın köşelerinin dışına yapıştırılacak (ID0 sol-üst, ID1 sağ-üst, ID2 sağ-alt, ID3 sol-alt; "üst" = ekran görüntüsünün üst kenarı). Ölçüler henüz alınmadı → `ScreenConfig` içinde parametre, varsayılan placeholder.

## Koordinat sistemleri (raporda da aynen kullanılacak — DEĞİŞTİRME)
| Frame | Origin | Eksenler | Birim |
|---|---|---|---|
| C (kamera) | optik merkez | x sağ, y aşağı, z ileri (OpenCV) | mm |
| W (pencere) | ekranın görünen alanının merkezi | x sağ, y yukarı (ekran görüntüsünün üstü), z ekrandan **dışarı, izleyiciye doğru** | mm |
| V (sanal dünya) | W ile çakışık (V = W) | W ile aynı | mm |
| U (Unity) | W merkezinde | **U = (x_W, y_W, −z_W)**, 1 Unity birimi = 1 mm | mm |

- Sanal dünya ekranın **arkasında**: W'de z < 0 ⇔ Unity'de z > 0. Ekrandan dışarı taşan nesneler Unity'de z < 0 (sadece frustum içinde kalacak kadar).
- Ekran köşeleri W'de: (±w/2, ±h/2, 0).
- Monitör masada yatay olsa da tüm hesap W'de olduğu için matematik değişmez. Sanal dünyada "yukarı" (gökyüzü) = izleyiciye doğru = Unity **−z**; "aşağı" (yer) = Unity **+z**.

## Ana matematik
- Pose: `solvePnP` (16 marker köşesi, W koordinatları ↔ görüntü noktaları) → X_C = R·X_W + t.
  Planar hedef: `SOLVEPNP_IPPE` iki çözüm verir (`solvePnPGeneric`); göz ekranın önünde olan (e_z > 0) ve reprojection hatası küçük olanı seç. Marker'lar ekranla aynı düzlemde değilse (yükseklik farkı) `SOLVEPNP_SQPNP`/`ITERATIVE` kullan.
- Göz (kamera merkezi) W'de: **e = −Rᵀ t**.
- Off-axis projeksiyon (Kooima, ekran W'de z=0 düzleminde, eksen-hizalı), near = n:
  `l = (−w/2 − e_x)·n/e_z`, `r = (w/2 − e_x)·n/e_z`, `b = (−h/2 − e_y)·n/e_z`, `t = (h/2 − e_y)·n/e_z`.
  Unity kamerası: pozisyon `(e_x, e_y, −e_z)`, **rotasyon her zaman identity** (+z'ye bakar, ekran normaline hizalı). `camera.projectionMatrix` = glFrustum formunda **elle kurulmuş** matris (ödev şartı: hazır head-tracking paketi / `Matrix4x4.Frustum` kullanma):
  ```
  [2n/(r-l)   0        (r+l)/(r-l)    0         ]
  [0          2n/(t-b) (t+b)/(t-b)    0         ]
  [0          0        -(f+n)/(f-n)   -2fn/(f-n)]
  [0          0        -1             0         ]
  ```
  Render hedefi: en-boy oranı **w:h** olan RenderTexture → RT'nin 4 köşesi = fiziksel ekranın 4 köşesi.
- Compositing: ekran köşelerini `projectPoints(corners_W, rvec, tvec, K, dist)` ile görüntüye yansıt → RT köşelerinden bu 4 noktaya homografi H → GPU shader'da her çıktı pikseli için H⁻¹ ile RT'den örnekle, dışında kamera görüntüsü.
- Kararlılık: e üzerinde sabit-hız Kalman filtresi (durum 6: konum + hız). Jitter (filtre öncesi/sonrası, mm std) raporlanacak.

## Klasör yapısı (yeni kod buraya)
```
Assets/FishTank/
  Scripts/Core/      ScreenConfig, OffAxisCamera, IEyeProvider, KeyboardEyeProvider
  Scripts/Tracking/  (Aşama B) MarkerPoseTracker, EyeKalmanFilter
  Scripts/Composite/ (Aşama B) Compositor + Shaders/
  Scripts/Scenes/    TunnelSceneBuilder, CampusWorldBuilder, ...
  Scripts/Metrics/   (Aşama C)
  Scenes/            TunnelTest.unity, CampusWorld.unity, Main.unity
  Data/              campus_osm.json vb.
tools/               Python yardımcı scriptleri (OSM çekme/dönüştürme)
docs/                planlar, rapor notları
```

## Git
- Repo yoksa `git init` + standart Unity `.gitignore` (Library/, Temp/, Logs/, UserSettings/, *.csproj, *.slnx, .vscode/ …).
- **`Assets/OpenCVForUnity/` ve `.meta`'sı git'e GİRMEYECEK** (Asset Store lisansı yeniden dağıtımı yasaklar; README'de "OpenCV for Unity'yi Asset Store'dan ekleyin" yazılacak).
- Commit'leri kullanıcı onaylayınca at; mesajlar kısa ve İngilizce.

## Aşamalar
- **A (şimdi, donanımsız):** off-axis kamera + klavyeyle taklit göz + tünel test sahnesi + sanal dünya (minyatür GTÜ). → `docs/ASAMA_A.md`
- **B (kod hazır, simüle kamerayla test edildi; gerçek ölçüler ve gerçek kamera testi bekliyor → `docs/ASAMA_B.md`):** marker tespiti, solvePnP, göz, Kalman, compositing, gerçek kamerayla tünel testi.
- **C:** ölçümler (reprojection/köşe hatası, jitter, fps, gecikme), video, rapor, README.
