# Nerede kaldık (30.12.2026)

Teslim: 8 Ocak 2027. Aşama A ve B'nin kodu bitti, gerçek kamerada marker'lar bulundu ve pencere ekrana oturdu. Son düzeltmeler (köşe penceresi, filtre hız sınırı, yeni kampüs yerleşimi) **gerçek telefonla henüz denenmedi**.

## Sıradaki adım: Mümincan'ın yapacağı 5 dakikalık deneme
0. Bilgisayar telefonun internet paylaşımına bağlı olsun (okul Wi-Fi'ında görüntü geç geliyor).
1. Evertouch'ta açık renkli tam ekran bir şey aç. `Main.unity` → Play → **V**.
2. Telefonu ekranın çevresinde gezdir, arada 1–2 saniye dur. Sayaç 20'ye gelince "LAYOUT SAVED" yazar. Px değeri yaklaşık 3'ten 1'in altına inmeli. L'ye basmak gerekmiyor. "NOT USED" derse tekrarlama, haber ver.
3. Telefonu sabitle, **J**, 10 saniye bekle (jitter).
4. Telefonu bilgisayar ekranına tut, **N**, 30 saniye bekle (gecikme).
5. **M** ile tünelin ve kampüsün birer ekran görüntüsünü masaüstüne bırak.

## Sonra Claude'un yapacakları
- `Recordings/` içindeki yeni `layout_*.json`, `tracking_*` ve `latency_*` dosyalarını incele. Kontrol: alt boşluk cetvelle 26 mm, ilk hesapta yaklaşık 29 mm çıkmıştı.
- `docs/REPORT_DRAFT.md` içindeki [TODO] yerlerini gerçek ölçümlerle doldur.

## Açık konular
- Kamera 24 fps veriyor (ödev metni 30 istiyor, puan tablosu "15 fps or more" diyor). USB kablo ve parlak ışık denenmedi; macOS üzerinden 30'a sabitlemek işe yaramadı.
- Deneme sürümünün filigranı marker'ları kapatabiliyor. Paralı sürüm Mümincan'ın kararı.
- Bonus: gerçek fish-tank modu (+5) kodda var (Display 2), denenmedi. Örtüşme ve ışık (+3) yapılmadı.
- Kalan teslimler: rapor (en fazla 8 sayfa), 2–3 dakikalık video, canlı demo.
