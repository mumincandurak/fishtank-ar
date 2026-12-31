# Nerede kaldık (31.12.2026)

Teslim: 8 Ocak 2027. Aşama A ve B'nin kodu bitti, gerçek kamerada marker'lar bulundu ve pencere ekrana oturdu. Takip gerçek telefonla çalışıyor (31.12, 13:05).

## 31.12 denemeleri
- **Marker kenarları:** dedektör marker'ı siyah çerçeveyle birleştiriyordu (1,5-5 mm kayma). `MarkerEdgeRefiner` ile çözüldü; gerçek karelerde köşeler gözle kontrol edildi.
- **Karton düz değil:** marker'lar 4-12 derece eğik, köşe yükseklikleri arasında yaklaşık 10 mm fark var. Düz model 1,98 px veriyordu ("NOT USED"). `ScreenConfig.markerTilts` ve `LayoutSolver` artık her marker'ın eğimini ve yüksekliğini de hesaplıyor: 0,80 px, ekran köşesi medyanı 0,51 px. 20 görünümün iki yarısı ayrı ayrı aynı sonucu veriyor.
- Yerleşim 11:16 kaydından C# çözücüsüyle Unity dışında hesaplandı ve `ScreenConfig.asset`e yazıldı (`measured: 1`). **Bu ayarla gerçek kamera denemesi yapılmadı.** Karton oynarsa veya ekran yerinden çıkarsa **L** ile yeniden ölç.
- Poz 240/240 karede var (önceden 131/223). Gecikme 145 ms (123-157), çizim 349 fps, takip 11,8 ms, kamera 24 fps (Yüksek Güç modu).
- Jitter kaydı (11:20) rapora girmez: 4 marker görünürken göz y = -263 ± 1 mm, ama 2 markera düşünce 84 mm sıçrıyor (43/240 karede 2-3 marker var; filigran marker'ı kapatabiliyor). Beklenti: eğimli modelle marker sayısı değişince sıçrama çok azalır; yeni **J** kaydında marker sayısına göre göz ortalamasını karşılaştır.
- **Telefonun görüntüyü döndürmesi:** `OrientationLock` ani 180 derece dönüşü marker yönünden anlayıp geri çeviriyor (**O**: elle çevir). İlk sürüm hızlı el hareketini 90 derece dönme sanıp "dikey mod"da takılı kalabiliyordu; 12:57 denemesinde görüntünün kalıcı gitmesinin en olası nedeni bu. Artık yalnızca 150 derece üstü sıçramaya bakıyor, dikey mod durumu kaldırıldı.
- **Jitter (12:26, telefon sabit, 240 kare):** 4 marker görünen 182 karede ham std 0,03 / 0,02 / 0,02 mm. Tüm kayıtta ham 3,95 / 2,88 / 1,47, filtreli 4,13 / 3,08 / 1,80 mm: fark tamamen marker eksilince (58 kare) oluşan yaklaşık 10 mm'lik sıçramalardan, filtre bunu azaltmıyor. Reprojection 1,33 px, ekran köşesi 2,04 px.
- Sıçrama için denenenler (kayıtlı 20 görünüm, Unity dışında): 4 marker varken öğrenilen köşe sapmasını düşmek yalnızca aynı bakış noktasında işe yarıyor, 7 cm ve ötesinde yaramıyor. K, distorsiyon veya kare başına odak düzeltmesi sorunu çözmüyor (görülmemiş görünümde 0,78 px -> en iyi 0,57 px; sıçrama 10 -> 8 mm).
- **`CornerOffsets` eklendi:** 4 marker varken öğrenilen köşe sapması, marker eksilince düşülüyor (göz 10 mm içindeyken tam, 40 mm'de sıfır). Bildirilen reprojection hatası düzeltilmemiş köşelerden hesaplanıyor. Gerçek kamerayla denenmedi; yeni sabit **J** kaydı gerekiyor.
- **12:33 kaydı (telefon sabit, 1,26 m):** düzeltme devreye girmedi, çünkü öğrenme sınırı 2,5 px iken hata 2,64 px'ti; sınır 4 px yapıldı, yarım kapanan marker'ın bozuk sapması da artık öğrenilmiyor. 4 marker'lı 214 karede ham std 0,12 / 0,11 / 0,13 mm, 2 marker'da yaklaşık 30 mm sıçrama.
- **iPhone iki farklı kırpma veriyor (önemli, rapora girecek):** aynı duruştan iki kare (12:57:43 ve 12:58:16) arasında yalnızca merkezden 0,894 ölçek var, dönme yok, eşleşme 0,2 px. Kayıtlı karelerin neredeyse hepsi 1,00 veya 0,894'e oturuyor (iki kare 0,66). Turlar geniş kırpmayla başlıyor, sonra kalibrasyondakine geçiyor. Yanlış K ile 3-3,7 px, doğrusuyla 0,4-0,9 px. Center Stage değil (kapalıydı). Telefonun bunu neden yaptığı bilinmiyor.
- `CropDetector` hangi kırpmanın geçerli olduğunu marker hatasından anlıyor, `CameraCalibration.Scaled` K'yi ona göre değiştiriyor. Gerçek kamerayla denenmedi. Sol üstte 1'den farklıysa "crop 0.89" yazıyor.
- Yerleşim 12:42 turunun yakınlaşmamış 12 karesinden yeniden hesaplandı: marker 0,48 px, ekran köşesi 0,39 px (tahmin edilen değil, uyum hatası).

- **13:05 kaydı: rapora girecek ölçüm (telefon sabit, 241 kare, kırpma ve sıçrama düzeltmeleriyle):** poz 241/241; ham std 0,008 / 0,019 / 0,018 mm, filtreli 0,007 / 0,019 / 0,017 mm; kareden kareye ham 0,006 / 0,009 / 0,011, filtreli 0,002 / 0,003 / 0,004 mm. Marker 1,04 px, ekran köşesi 1,00 px. 124 karede yalnızca 3 marker vardı, göz ortalaması 0,02 mm'den az değişti. Kamera 24 fps, takip 15,9 ms, çizim 175 fps. Gecikme 145 ms (11:21).
- Raporda dürüst anlat: sabit kamerada gürültü zaten çok küçük, filtre konum yayılımını değil kareden kareye titreşimi yaklaşık 3 kat azaltıyor. Elde tutulan kamerada filtrenin etkisi ayrıca ölçülmedi.

## Kampüs görünümü (31.12)
- Önden bakınca düz harita gibi duruyordu. `Main.unity`: yükseklik abartması 2 -> 3, güneş alçaldı (uzun gölge). İki sahnede de: süzülen martılar, aşağı doğru kararan ahşap kenar. Balonlar Mümincan'ın isteğiyle kaldırıldı (eski gizli balon dahil).
- Aynı merkeze alçalındı: zemin 480 -> 420 mm, ölçek 0,85 -> 1,05 mm/m, harita kayması 261 mm (önden 800 mm'den bakınca yaklaşık %30 büyük).
- Önden, soldan ve sağdan önizleme resimleriyle karşılaştırıldı, 78 test geçti. **Play'de ve gerçek kamerayla denenmedi.**
- Ara sıra kalan `EyeIsRecoveredFromASimulatedPicture` testi çözüldü: filigran her 31 karede bir yer değiştiriyor, test yalnızca 20 kare deniyordu (şimdi 100).
- iPhone'un üçüncü kırpması bulundu: 0,77 (14:51 kaydının ilk 70 saniyesi). `CropDetector`e eklendi; kayıtta sanal dünyanın kaybolduğu 31-38. saniyelerde hata 10-12 px'ten yaklaşık 1 px'e indi. Telefonla canlı denenmedi.
- Testler ve önizleme açık Unity'de `unity command` ile Play'e basmadan çalıştırılabiliyor.

## Teslim malzemesi (31.12)
- **Video:** `docs/fishtank_video.mp4` (2:03, 1080p, müzikli, İngilizce başlıklı; git dışında). Teams dosyaları: `~/Desktop/Teslim/`. İki ekran kaydından kesildi; pencerenin kaydığı veya kaybolduğu anlar çıkarıldı.
- **Rapor:** `docs/REPORT.md` -> `docs/REPORT.pdf` (5 sayfa, sınır 8), görseller `docs/figures/`.

## Sıradaki adım: Mümincan
1. Telefonla 1-2 dakika dene: yeni 0,77 kırpmasıyla pencere artık kaybolmuyor mu?
2. Raporu oku, videoyu izle.
3. Demo provası: telefonu başkası gezdirsin.
4. İsteğe bağlı: menü çubuğu gizliyken fish-tank çekimi (tünel de olsun).

## Açık konular
- Kamera 24 fps veriyor (ödev metni 30 istiyor, puan tablosu "15 fps or more" diyor). USB kablo ve parlak ışık denenmedi; macOS üzerinden 30'a sabitlemek işe yaramadı.
- Deneme sürümünün filigranı marker'ları kapatabiliyor. Paralı sürüm alınmayacak.
- Bonus: gerçek fish-tank modu (+5) çalışıyor, videoda ve raporda var. Örtüşme ve ışık (+3) yapılmadı.
- Kalan teslimler: raporun ve videonun son kontrolü, canlı demo.
