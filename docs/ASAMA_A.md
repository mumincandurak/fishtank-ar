# Aşama A — Donanımsız hazırlık: off-axis kamera, tünel sahnesi, "Masadaki Delik: Minyatür GTÜ"

Önce `CLAUDE.md`'yi oku (koordinat sistemleri ve matematik orada, değiştirme). Bu aşamada kamera/marker yok; göz konumunu klavyeyle taklit ediyoruz. Amaç: yarın gerçek tracking bağlandığında sadece "göz kaynağını" değiştirmek.

Her adımdan sonra dur, kullanıcıya ne yaptığını Türkçe kısaca anlat, Unity'de neyi test edeceğini söyle ve sonucu bekle.

---

## A0. Hazırlık
- Git durumunu kontrol et; yoksa `CLAUDE.md`'deki kurallarla başlat (`Assets/OpenCVForUnity` hariç!).
- `ProjectSettings/ProjectSettings.asset` içindeki `activeInputHandler` değerine bak: yeni Input System aktifse klavye için `UnityEngine.InputSystem.Keyboard.current` kullan, eski `Input.GetKey` kullanma (Unity 6'da exception atar).
- `Assets/FishTank/...` klasör yapısını kur.

## A1. Çekirdek: `ScreenConfig` + `OffAxisCamera` + göz sağlayıcı
1. **`ScreenConfig`** (ScriptableObject, `Assets/FishTank/ScreenConfig.asset`): `screenWidthMm`, `screenHeightMm` (placeholder **344 × 194** — 15.6" 16:9; kullanıcı yarın ölçecek), `nearMm = 10`, `farMm = 20000`, `rtWidthPx = 1920` (yükseklik oranla hesaplanır). Aşama B için boş bırakılacak alanlar: marker ölçüleri/konumları, marker düzlem ofseti.
2. **`IEyeProvider`** arayüzü: `bool TryGetEye(out Vector3 eyeW_mm)` (W koordinatında, e_z > 0).
3. **`KeyboardEyeProvider`**: başlangıç e = (0, 0, 450) mm. Ok tuşları/WASD → e_x, e_y (±, saniyede ~150 mm), Q/E → e_z (min 80 mm). R → sıfırla. Ayrıca "otomatik tur" modu (T tuşu): göz yavaşça bir elips üzerinde dolaşsın (sert yan açılar dahil, örn. e_x ∈ [−350, 350]) — video ve test için faydalı.
4. **`OffAxisCamera`** (Unity Camera'ya eklenir): her `LateUpdate`'te
   - göz sağlayıcıdan e'yi al, kamerayı `(e_x, e_y, −e_z)`'ye koy, `rotation = identity`,
   - l, r, b, t'yi `CLAUDE.md`'deki formülle hesapla, glFrustum matrisini **elle** kur, `camera.projectionMatrix`'e ata,
   - kamerayı `ScreenConfig` en-boy oranında bir **RenderTexture**'a render ettir.
   - Fonksiyonları test edilebilir tut (saf static `BuildOffAxisProjection(...)`).
5. **`WindowDisplay`**: RT'yi Game view'da tam ekran, en-boy oranı korunarak (letterbox) göstersin (UI RawImage veya Graphics.Blit). Bu aynı zamanda ileride "true fish-tank modu" (bonus +5) çıktısı: RT doğrudan fiziksel monitörde gösterilecek.
6. Küçük HUD: e (mm), fps.
7. **Kullanıcıya anlat:** neden kamera dönmüyor da frustum kayıyor; l,r,b,t'nin geometrik anlamı (göz→ekran köşelerine giden ışınların near düzlemini kestiği yerler); neden U = (x, y, −z).

**Kabul kriteri:** göz nereye giderse gitsin, z=0 düzlemindeki ekran dikdörtgeni RT'nin tam kenarlarına oturur.

## A2. Tünel test sahnesi (`Scenes/TunnelTest.unity` + `TunnelSceneBuilder`)
Ödevin zorunlu "geometric consistency check" sahnesi. Parametrik (ScreenConfig'ten w, h okur), runtime'da veya editor butonuyla oluşur.
- **Wireframe tünel:** ön dikdörtgen = ekran kenarları (Unity z = 0), arka dikdörtgen z = +1000 mm; köşeleri birleştiren 4 kenar; her 200 mm'de bir ara halka. Çizgi kalınlığı ~2 mm (LineRenderer veya ince quad'lar), parlak renk.
- **Bilinen derinlikte nesneler:** ekranın 100 mm, 500 mm ve 2000 mm arkasında birer küp (farklı renk + yanında derinlik etiketi "10 cm / 50 cm / 2 m"). 2 m'deki küp tünelin dışında/arkasında kalır, sorun değil.
- **Zemin ızgarası:** tünelin tabanında (y = −h/2 düzlemi) 50 mm aralıklı grid, z 0→2000.
- Arka plan koyu düz renk.
- **Kullanıcıya anlat:** bu sahne neden geometriyi kanıtlar (ön kenarlar her bakış açısında çerçeveye yapışık kalmalı; yakın nesne uzaktakinden daha az kayar/daha çok paralaks).

**Kabul kriteri (klavye gözüyle):** tünelin ön kenarları her e için RT kenarıyla çakışık; göz sola gidince tünelin dibi ve uzak küp ekranda sola kayar.

## A3. Sanal dünya: "Masadaki Delik — Minyatür GTÜ" (`Scenes/CampusWorld.unity`)
**Fikir:** taşınabilir monitör masaya yatay konuyor; ekran masada açılmış bir delik. Delikten aşağı bakınca derinlerde minyatür bir **Gebze Teknik Üniversitesi kampüsü** görünüyor. Sanal dünyada yukarı = Unity −z, yer = Unity +z.

Stil: **maket / diorama**, low-poly, düz pastel renkler, gölgeler açık. Gerçekçi doku YOK (hızlı ve tutarlı olsun). Notlandırmada bu kısım 5 puan → toplam süre hedefi **~2–3 saat**; mükemmeliyetçilik yapma.

### Katmanlar (derinlik = Unity z, mm; hepsi ScreenConfig'ten bağımsız parametre)
1. **Deliğin duvarları (z 0 → 35):** ekran kenarından aşağı inen kısa bir "kesik" — masanın kesiti gibi ahşap renkli 4 iç duvar. Karşıdan neredeyse görünmez, yandan bakınca görünür → "delik" hissini verir ve ödevdeki "çerçevenin etrafından bakma" maddesini gösterir.
2. **Bulutlar (z 80 → 300):** yarı saydam beyaz low-poly bulut kümeleri, yavaşça kayıyor. En güçlü paralaks katmanı.
3. **Gizli sürpriz (z 40 → 150):** deliğin kenarının hemen altına, ekran dikdörtgeninin **dışına** (|x| > w/2 veya |y| > h/2) yerleştirilmiş, sadece sert yan açıdan görülebilen şeyler: (a) dev 3D **"GTÜ"** harfleri (Unity'nin 3D TextMesh'i veya basit extrude), (b) bir sıcak hava balonu. Karşıdan bakınca görünmemeli — bunu klavye gözüyle doğrula.
4. **Hareketli nesne (z ~ 450):** kampüsün üstünde daire çizen bir drone veya kuş sürüsü.
5. **Kampüs (zemin z ≈ +1200):** OSM verisinden binalar + yollar + yeşil alan. Bina yükseklikleri ölçek dışı **×3 abartılı** (maket etkisi + belirgin derinlik). Kampüs genişliği ekranın çok ötesine taşmalı (yan açıdan bakınca boşluk görünmesin; zemin düzlemi ≥ 4 m × 4 m, kampüs dışı düz yeşil/gri).
6. **Ekrandan dışarı taşan nesne (isteğe bağlı, toggle ile):** ekranın ~25 mm üstünde (Unity z ≈ −25) süzülen küçük bir kâğıt uçak veya "CSE 462" yazısı; ekranın merkezine yakın ve küçük olsun ki frustum'dan taşmasın. Varsayılan KAPALI.
- Işık: "yukarıdan" (−z'den +z'ye) gelen yumuşak directional light + ambient. Kamera background rengi zemin rengine yakın.

### OSM verisi (önce bunu yap, kullanıcıya göster)
1. `tools/fetch_osm.py` (Python 3, venv): Overpass API'den GTÜ ana kampüsünü çek (Gebze/Çayırova; `amenity=university` + `name~"Gebze Teknik"` alanının içindeki `building=*` way'leri, `highway=*` yolları, `landuse/leisure` yeşil alanları). Ham yanıtı `tools/raw_osm.json` olarak kaydet.
2. `tools/osm_to_unity.py`: lat/lon → kampüs merkezli yerel metre (equirectangular yeterli) → `Assets/FishTank/Data/campus.json`: binalar (poligon köşeleri [x,y] m, yükseklik m: `height` etiketi varsa o, yoksa `building:levels × 3.5`, yoksa 12 m; `name`), yollar (polyline + genişlik), yeşil alanlar (poligon).
3. Matplotlib ile üstten görünüm PNG'si (`tools/campus_preview.png`) çıkar, bina sayısını raporla, **kullanıcıya göster ve onay al** (doğru kampüs mü, eksik var mı?).
4. Veri yetersizse (<10 bina) dur ve kullanıcıya sor: elle birkaç ana bina (rektörlük, kütüphane, bilgisayar müh. binası…) kutu olarak yerleştirilebilir ya da "hayali kampüs"e geçilebilir.
5. Atıf: README'ye "Map data © OpenStreetMap contributors (ODbL)" eklenecek.

### Unity tarafı
- `CampusWorldBuilder`: `campus.json`'u TextAsset olarak oku; her bina için extrude mesh (taban poligonu ear-clipping ile üçgenle → çatı; yan duvarlar). Ölçek: kampüs ~1 km → sahnede ~**1600 mm** (parametre `metersToMm`), yükseklik × `heightExaggeration = 3`. Bina renkleri isimden/rastgele pastel paletten; isim etiketi YOK (kalabalık yapar).
- Yollar: zemin üstünde 1 mm yükseltilmiş açık gri şeritler; yeşil alanlar açık yeşil; birkaç yüz low-poly ağaç (koni + silindir, GPU instancing).
- Performans: 30+ fps (M5 Pro'da sorun olmamalı); mesh'leri birleştir (static batching).
- **Kabul kriteri (klavye gözüyle):** göz sola/sağa gidince bulutlar binalardan belirgin şekilde farklı kayıyor; sert yan açıda gizli "GTÜ" harfleri/balon ve deliğin ahşap duvarı görünüyor; karşıdan bakınca görünmüyor.

## A4. Kapanış
- Üç sahne de (`TunnelTest`, `CampusWorld`) aynı `OffAxisCamera` + `KeyboardEyeProvider` ile çalışıyor; göz sağlayıcı Inspector'dan değiştirilebilir (Aşama B'de `TrackedEyeProvider` gelecek).
- `docs/NOTES_A.md`: yapılanların kısa özeti + raporda kullanılacak noktalar (off-axis türetmesi, frame'ler, dünya tasarımı).
- Kullanıcı onaylarsa commit at.
