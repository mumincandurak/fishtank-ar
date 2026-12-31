# Nerede kaldık (31.12.2026)

Teslim: 8 Ocak 2027. Aşama A ve B'nin kodu bitti, gerçek kamerada marker'lar bulundu ve pencere ekrana oturdu. Son düzeltmeler (köşe penceresi, filtre hız sınırı, yeni kampüs yerleşimi) **gerçek telefonla henüz denenmedi**.

## 31.12 denemeleri
- **Marker kenarları:** dedektör marker'ı siyah çerçeveyle birleştiriyordu (1,5-5 mm kayma). `MarkerEdgeRefiner` ile çözüldü; gerçek karelerde köşeler gözle kontrol edildi.
- **Karton düz değil:** marker'lar 4-12 derece eğik, köşe yükseklikleri arasında yaklaşık 10 mm fark var. Düz model 1,98 px veriyordu ("NOT USED"). `ScreenConfig.markerTilts` ve `LayoutSolver` artık her marker'ın eğimini ve yüksekliğini de hesaplıyor: 0,80 px, ekran köşesi medyanı 0,51 px. 20 görünümün iki yarısı ayrı ayrı aynı sonucu veriyor.
- Yerleşim 11:16 kaydından C# çözücüsüyle Unity dışında hesaplandı ve `ScreenConfig.asset`e yazıldı (`measured: 1`). **Bu ayarla gerçek kamera denemesi yapılmadı.** Karton oynarsa veya ekran yerinden çıkarsa **L** ile yeniden ölç.
- Poz 240/240 karede var (önceden 131/223). Gecikme 145 ms (123-157), çizim 349 fps, takip 11,8 ms, kamera 24 fps (Yüksek Güç modu).
- Jitter kaydı (11:20) rapora girmez: 4 marker görünürken göz y = -263 ± 1 mm, ama 2 markera düşünce 84 mm sıçrıyor (43/240 karede 2-3 marker var; filigran marker'ı kapatabiliyor). Beklenti: eğimli modelle marker sayısı değişince sıçrama çok azalır; yeni **J** kaydında marker sayısına göre göz ortalamasını karşılaştır.
- **Telefonun görüntüyü döndürmesi:** Mac tarafında bir kilit ayarı bulunamadı. `OrientationLock` ani 180 derece dönüşü marker yönünden anlayıp geri çeviriyor; dikey moda geçerse uyarı veriyor. Program ters başlarsa **O**. Gerçek telefonla denenmedi.

## Sıradaki adım: Mümincan'ın yapacağı deneme
0. Unity'de Play'i durdur, derlensin; Test Runner > EditMode > Run All (73 test).
1. `Main.unity` -> Play -> **V**. Sol üstteki px değeri yaklaşık 1'in altında kalmalı, yandan bakınca da. Kalibrasyon turu gerekmiyor.
2. Telefonu daya, **J**, 10 saniye.
3. Yandan tünel ve kampüs ekran görüntüleri.

## Sonra Claude'un yapacakları
- `Recordings/` içindeki yeni kayıtları incele (artık her görünümün resmi de `layout_*/` klasöründe). Poz kaybı sürüyorsa CSV'deki `pose` sütunundan başla.
- `docs/REPORT_DRAFT.md` içindeki [TODO] yerlerini doldur.

## Açık konular
- Kamera 24 fps veriyor (ödev metni 30 istiyor, puan tablosu "15 fps or more" diyor). USB kablo ve parlak ışık denenmedi; macOS üzerinden 30'a sabitlemek işe yaramadı.
- Deneme sürümünün filigranı marker'ları kapatabiliyor. Paralı sürüm Mümincan'ın kararı.
- Bonus: gerçek fish-tank modu (+5) kodda var (Display 2), denenmedi. Örtüşme ve ışık (+3) yapılmadı.
- Kalan teslimler: rapor (en fazla 8 sayfa), 2–3 dakikalık video, canlı demo.
