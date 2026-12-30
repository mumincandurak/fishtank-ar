# Aşama B: marker'lardan pencereye

## Senin yapacakların
1. Marker'ları **%100 ölçekle** bas ("sayfaya sığdır" kapalı). Siyah karenin kenarını cetvelle ölç. 40 mm değilse sorun değil, ölçtüğün değeri gir.
2. Yapıştır: ID0 sol-üst, ID1 sağ-üst, ID2 sağ-alt, ID3 sol-alt. Çevresinde beyaz pay kalsın, kâğıt dümdüz dursun.
3. Ölç (mümkünse 0,5 mm hassasiyetle) ve `Assets/FishTank/ScreenConfig.asset` içine yaz:
   - ekranın **görünen** alanının genişliği ve yüksekliği (çerçeve hariç)
   - her marker'ın merkezi, ekranın ortasına göre (x sağ, y yukarı)
   - marker düzleminin yüksekliği: ekran yüzeyinden aşağıdaysa eksi (örn. −6)
   - yan yapıştırılan marker varsa çeyrek dönüş sayısı (saat yönünde)
   - sonra *Measured* kutusunu işaretle
4. `Main.unity` → Play → **V**. Önce **M** ile tünele geç: pencerenin sarı kenarı ekranın kenarına oturmalı.

**Mesafe:** kalibre edilen lens dar (yatay yaklaşık 43°). Şimdiki yer tutucu ölçülerle dört marker'ın kadraja girmesi için kamera yaklaşık **65–70 cm** uzakta olmalı. Yaklaşınca marker sayısı düşer; 45 cm'de hiçbiri tam görünmez. Marker'ları ekrana yakın yapıştırmak yardımcı olur.

## Matematik
- **Poz:** solvePnP, 16 köşenin W'deki yeriyle görüntüdeki yerinden X_C = R·X_W + t'yi bulur. Bozulma katsayıları çözücüye verilir, köşeleri ayrıca düzeltmek aynı düzeltmeyi iki kez yapmak olurdu.
- **İki çözüm:** düzlemsel hedefte IPPE iki poz verir. Ekranın önünde olan (e_z > 0) ve yeniden izdüşüm hatası küçük olan seçilir. Hatalar birbirine yakınsa bir önceki göze yakın olan alınır.
- **Marker düzlemi h kadar kayıksa:** X_M = X_W − (0,0,h) olduğundan t_W = t_M − R·(0,0,h).
- **Göz:** kamera merkezi C'de sıfırdır: 0 = R·e + t → **e = −Rᵀt** (R dik matris, tersi devriği).
- **Kalman:** durum konum + hız, p' = p + v·dt. Eksenlerin gürültüsü bağımsız kabul edildiği için 6 boyutlu filtre üç adet 2 boyutluya ayrılır. İvme gürültüsü uyarlanır: duran elde küçük (sakin), ölçüm tahminden 3σ saparsa büyük (hızlı takip).
- **Compositing:** her çıktı pikselinin bozulması geri alınır, sonra dört köşeden bulunan homografi ile dokudaki yeri okunur. Homografi yalnız bozulmasız koordinatlarda geçerlidir, bu yüzden sıra önemli.
- **Eşzamanlılık:** poz hangi kareden hesaplandıysa o kare gösterilir. Bu yüzden pencere kameranın gerisinde kalmaz.

## Simülasyonda ölçülenler (29.12.2026)
Bunlar **simüle kameranın** sonuçları, raporda gerçek ölçümlerin yerine geçmez. Görüntü gerçek K ve bozulmayla çizildi, gürültü %1; ölçüler yer tutucu.

| Ölçü | Değer |
|---|---|
| Göz hatası, sabit bakış (0, −400, 620), 10 s | ort. 0,39 mm |
| Göz hatası, 3 marker, eğik bakış (−600, −150, 500) | ort. 1,1 mm |
| Aynı bakış, aynı kenardaki yalnız 2 marker | ort. 6,3 mm |
| Yeniden izdüşüm RMS | 0,29 px |
| Ekran köşesi hatası (izdüşüm ↔ görüntüde bulunan) | 0,33 px |
| Takip süresi | 2,9 ms / kare |
| Kamera / çizim hızı | 30 / 189 fps |

Gürültü %5'e çıkarılınca kareden kareye titreme 0,67 → 0,17 mm düştü. Toplam standart sapma çok az düştü (0,74 → 0,63 mm): deneme sürümünün gezen filigranı marker'ları sırayla kapatıyor, görünen marker sayısı değişince göz yavaşça kayıyor ve filtre bunu hareket sanıyor. El titremesi eklenince filtre biraz geriden geliyor (ortalama hata 0,82 → 1,22 mm). Rapor için ölçüm **J** tuşuyla, gerçek kamera sabitken yapılacak.

## Gerçek kurulum (30.12.2026)
- Marker'lar ekranın üstünde ve altında, kısa kenarlarla hizalı. Cetvelle: görüntü ile siyah kare arası üstte sol 9, sağ 10, altta 26 ve 26 mm; görüntü 350 × 197 mm.
- **Yerleşim kamerayla ölçülür** (`LayoutSolver`): 20 farklı bakıştaki marker ve ekran köşelerinden bütün kamera pozları, marker yerleri, açıları, marker düzleminin yüksekliği ve ekran boyu birlikte bulunur (bundle adjustment, Levenberg-Marquardt, Huber ağırlığı). Gerçek kamerada, ölçüm bitene kadar arka planda kendiliğinden toplanır; L tuşu yeniden başlatır.
- İlk iki ölçüm reddedildi (marker hatası 2,9 ve 3,1 px). Sebep: köşe hassaslaştırma penceresi (8 px) ekranın siyah çerçevesine uzanıyor, ekrana bakan köşeleri 2–4 mm kaydırıyordu. Dış köşeler sağlamdı. Pencere marker hücresinin 0,3 katına indirildi; gerçek fotoğrafta iç köşe hatası 4,4 → 0,2 px. **Bunu simülasyon göstermemişti**, bu yüzden gerçek fotoğraf test verisi oldu.
- `ScreenConfig`'deki şimdiki değerler bu iki kaydın yalnız dış köşeleriyle çözüldü (dış köşe hatası 0,6 px). İki kayıt ayrı ayrı 345,1 ve 345,8 mm ekran eni verdi. Ölçek cetveldeki 350 mm'ye göre ayarlandı; marker kenarı buna göre 40,5 mm. Cetvelle uyuşmayan yer: alt boşluk 26 yerine yaklaşık 29 mm çıktı, yeni ölçümle kontrol edilecek.
- İlk gerçek kayıt, yaklaşık ölçülerle: izdüşüm hatası 2,3–2,8 px, ekran köşesi 2,2–2,5 px. İki marker kaybolunca göz 200 mm sıçradı; bu yüzden L ile ölçüm ve filtrede hız sınırı eklendi.
- **Gecikme:** okulun Wi-Fi ağında görüntü belirgin geç geliyordu, bilgisayar telefonun internet paylaşımına bağlanınca düzeldi. Demoda telefonun paylaşımı (veya kablo) kullanılacak.

## Bilinen sınırlar
- **Kare hızı:** telefon 29.12.2026 akşamı 1280x720'de 24 fps verdi (30 istenmişti); çizim aynı anda 170 fps üstündeydi. Ödev 30 fps istiyor. Işığı artırıp yeniden ölçülecek.
- Bir marker'ın tek köşesi kapanırsa o köşe birkaç piksel kayabiliyor. Hata 0,8 pikseli geçince her köşe sırayla dışarıda bırakılıyor ve bozuk olan bulunuyor.
- Uçtan uca gecikme henüz ölçülmedi (kameranın kendi gecikmesi yazılımdan görülmüyor; ekrandaki sayacı filme alarak ölçülecek).
- Filigran marker'ı kapatınca o marker bulunamıyor. Kalan marker'larla devam ediliyor, ama hata büyüyor. Kesin çözüm paralı sürüm.
