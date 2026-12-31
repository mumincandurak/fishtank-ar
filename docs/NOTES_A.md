# Aşama A notları (rapor için)

## Ne yapıldı
- **Off-axis kamera** (`OffAxisCamera`): göz konumundan ve ekran ölçüsünden projeksiyon matrisini elle kurar, dünyayı ekranla aynı en-boy oranında bir dokuya çizer.
- **Taklit göz** (`KeyboardEyeProvider`): klavyeyle gezen göz. `IEyeProvider` arayüzü sayesinde Aşama B'de yerini marker takibi aldı, kamera kodu değişmedi.
- **Tünel sahnesi**: derinliği bilinen halkalar. Geometrinin doğru olduğunun kanıtı.
- **Sanal dünya**: minyatür GTÜ kampüsü.

## Koordinatlar
W: ekranın ortası, x sağ, y yukarı, z ekrandan izleyiciye doğru. V = W. Birim mm.
Unity sol elli olduğu için **U = (x_W, y_W, −z_W)**. Ekranın arkası W'de z < 0, Unity'de z > 0.

## Off-axis projeksiyonun çıkarımı
Göz e = (e_x, e_y, e_z), ekran z = 0 düzleminde ve köşeleri (±w/2, ±h/2, 0).
Göz ekrana dik bakar; ekran düzlemine uzaklığı d = e_z.

1. Gözden bakınca ekranın sol kenarı x yönünde (−w/2 − e_x), sağ kenarı (w/2 − e_x) kadar uzaktadır.
2. Yakın düzlem gözden n uzakta. Benzer üçgenlerle ekrandaki her uzunluk n/e_z ile küçülür:

   l = (−w/2 − e_x)·n/e_z, r = (w/2 − e_x)·n/e_z, b = (−h/2 − e_y)·n/e_z, t = (h/2 − e_y)·n/e_z

3. Bu dört sınır glFrustum matrisine girer:

   ```
   [2n/(r-l)   0          (r+l)/(r-l)    0         ]
   [0          2n/(t-b)   (t+b)/(t-b)    0         ]
   [0          0         -(f+n)/(f-n)   -2fn/(f-n) ]
   [0          0         -1              0         ]
   ```

Göz tam ortadaysa l = −r ve b = −t olur, üçüncü sütundaki kayma terimleri sıfırlanır: sıradan simetrik kamera.
Göz yana kayınca **kamera dönmez**, yalnız frustum eğilir. Kamerayı ekrana döndürmek yanlış olurdu, çünkü görüntü düzlemi ekran düzlemine paralel kalmazdı.

**Doğrulama:** ekranın dört köşesi bu matrisle dokunun tam dört köşesine düşmeli. Testlerde ve çalışırken ölçülen fark 0,001 pikselin altında (`MaxCornerErrorPx`).

## Sanal dünya
- Yer planı OpenStreetMap'ten (`tools/fetch_osm.py`, `osm_to_unity.py` → `Data/campus.json`), ölçek 1 m = 1,54 mm. Yer düzlemi ekranın 700 mm arkasında.
- Bina biçimleri fotoğraflara bakılarak elle modellendi. Kat yükseklikleri ve küçük ayrıntılar tahmindir, ölçülmedi.
- Ekran kenarındaki ahşap çerçeve (50 mm derin) yakın bir referans verir: göz oynayınca kampüse göre kayar, derinlik hissinin çoğu bu paralakstan gelir.
- Pencerenin yaklaşık 200 mm arkasındaki martılar ve bulutlar ara derinlik katmanıdır. Ekranda görünen nokta s = p + (e − p)·z/(e_z + z) olduğundan (z: ekranın arkasındaki derinlik), göz Δe kayınca nokta Δe·z/(e_z + z) kayar: farklı derinlikler farklı hızda kayar.
- Ana sahnede yükseklikler 3 kat abartılıdır; gerçek oranlarla kampüs yukarıdan düz harita gibi görünür.
- Marmaray, arabalar ve yayalar hareketlidir. Kelebek ekrandan **dışarı** uçar (z_W > 0), fakat her karede göz-ekran piramidinin içinde tutulur. Piramidin dışına çıkan bir nesne ekran kenarında kesilir ve yanılsama bozulur.
