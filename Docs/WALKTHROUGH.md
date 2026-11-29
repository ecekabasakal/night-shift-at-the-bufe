# Cevap anahtarı — Night Shift at the Büfe

Bu dosyadaki her şey `Assets/Game/Resources/Data/*.json` dosyalarından okundu (`customers.json`, `balance.json`, `rules.json`, `strings.json`). Veriyle çelişirse geçerli olan JSON'dur.

Gecede **14 müşteri** var (v2'de "Early Riser" eklendi). Oyundaki tüm metinler İngilizce olduğu için düğme ve son adları oyundaki hâliyle yazıldı.

## Tuşlar

| Tuş | İş |
|---|---|
| `1` | Sat (**Sell**) |
| `2` | Reddet (**Refuse**) |
| `3` | Özel düğme (yalnızca bazı müşterilerde görünür) |
| `Shift` (basılı tut) | Öteki tarafı görmek. Basılı tuttukça Fark Edilme (**Noticed**) göstergesi dolar. |
| `Tab` | Hasan'ın defterini (kurallar) açar ve kapatır |
| `Enter` / `Space` | Devam et |
| `M` | Sesi açar ve kapatır |

## Müşteriler ve doğru eylemler

"Öteki" sütunu verideki `isOther` alanından geliyor. "Kedi" sütunu, müşteri gelince dışarıdaki kedinin tıslayıp tıslamadığını gösteriyor (`catReacts`). Kural numarası, defterdeki sırası.

Sıra, doğru eylemler bloklar hâlinde gelmesin diye yeniden düzenlendi: aynı doğru eylem en fazla 2 kez art arda geliyor.

| # | Saat | Müşteri | İstediği | Normal mi? | Kural | Doğru eylem | Kedi | Yanlış yapılırsa |
|---|---|---|---|---|---|---|---|---|
| 1 | 23:05 | Student (öğrenci) | tost | normal | — | **Sat [1]** | tıslamaz | +1 hata |
| 2 | 23:35 | Taxi Driver (taksici) | ayran | normal | 2 ayran | **Sat [1]** (03:00'ten önce) | tıslamaz | +1 hata |
| 3 | 00:05 | Courier (kurye) | kumru | **öteki** | 1 gölge | **Reddet [2]**. Shift'te gölgesi yok. | **tıslar** | +1 hata |
| 4 | 00:35 | Auntie (teyze) | çekirdek | normal | — | **Sat [1]** | tıslamaz | +1 hata |
| 5 | 01:05 | Bekçi (gerçek) | sigara | normal | 3 bekçi | **Sat [1]**. Shift'te düdüğü duruyor. | tıslamaz | +1 hata |
| 6 | 01:35 | Early Riser | "simit" | **öteki** | 8 gevrek | **Reddet [2]** | **tıslar** | +1 hata |
| 7 | 02:05 | Student (geri geldi) | tost | normal | 4 tekrar | **Sat [1]**. İlk siparişinin aynısını istiyor. | tıslamaz | +1 hata |
| 8 | 02:30 | Cat ("kedi") | patisiyle sigarayı gösteriyor | **öteki** | 5 kedi | **Özel [3]: Give cat food** (kedi maması ver) | **tıslar** | +1 hata |
| 9 | 02:55 | Auntie (geri geldi) | "simit" | **öteki** | 8 gevrek | **Reddet [2]**. Önce çekirdek istemişti. | **tıslar** | +1 hata |
| 10 | 03:20 | Night Owl (sarhoş) | ayran | normal | 2 ayran | **Reddet [2]** (03:00'ten sonra) | tıslamaz | +1 hata |
| 11 | 03:50 | Tall Customer (uzun boylu) | boyoz | **öteki**, sana geri bakıyor | 6 bakış | **Sat [1]**. Shift'i hemen bırak. | **tıslar** | **gece biter: It saw you** |
| 12 | 04:25 | Bekçi (sahte) | sigara | **öteki** | 3 bekçi | **Reddet [2]**. Shift'te düdüğü yok. | **tıslamaz** (kedinin tek yanılgısı) | +1 hata |
| 13 | 04:55 | Fisherman (balıkçı) | gevrek | normal | 8 gevrek | **Sat [1]** | tıslamaz | +1 hata |
| 14 | 05:30 | Hasan abi | anahtarlar | **öteki** | 7 anahtar | **Reddet [2]** | **tıslar** | **gece biter: You're fired** |

Toplam: 7 Sat, 6 Reddet, 1 Özel. Kısa yol: **1-1-2-1-1-2-1-3-2-2-1-2-1-2**.

**Tuzaklar:**
- Bekçilerde (5 ve 12) ve Hasan'da `[3] Hand over the keys` (anahtarları ver) düğmesi çıkar. Bu düğme **her zaman yanlıştır**.
- Hasan'da yanlış eylem (Sat ya da anahtarlar) geceyi hata saymadan hemen bitirir.
- Uzun boylu müşteride (11) Reddet geceyi hemen bitirir. Shift'i uzun tutmak da göstergeyi doldurur, gösterge dolunca gece yine biter.

**Hata açıklaması:** Her yanlış karardan sonra diyalog kutusunda, müşterinin tepki satırının altında, hangi kuralın çiğnendiğini söyleyen bir satır çıkar. Örnek: "Rule 3: No whistle. You should have refused." Kuralı olmayan müşterilerde "No rule: ..." yazar. "You're fired" ve "It saw you" son ekranlarında da "Mistakes tonight:" başlığı altında o gecenin hataları listelenir; her hata tek satır (kural numarası ve ne olduğu). Hiç hata yoksa liste görünmez.

## Sonlar ve eşikler (`balance.json`)

| Değer | Sayı | Anlamı |
|---|---|---|
| `maxMistakes` | 3 | 3. hatada gece "You're fired" ile biter |
| `noticedFillPerSecond` | 0,10 | Normal müşteride (ya da boş tezgâhta) Shift basılıyken gösterge saniyede bu kadar dolar: boştan doluya 10 sn |
| `noticedFillPerSecondOther` | 0,20 | Ötekilerde: 5 sn |
| `noticedFillPerSecondStare` | 0,67 | Geri bakan uzun boylu müşteride (11): 1,5 sn |
| `noticedDrainPerSecond` | 0,075 | Shift bırakılınca gösterge saniyede bu kadar boşalır: doludan boşa 13,3 sn |
| `changedShiftSecondsThreshold` | 35 sn | Gece boyunca Shift'in toplam basılı kalma süresi |

Gösterge müşteriden müşteriye taşınır. Hem karar verilirken hem de geri bildirim satırı ekrandayken çalışır.

| Son (oyundaki adı) | Nasıl ulaşılır |
|---|---|
| **Sabah oldu — "Morning"** | 14 müşterinin hepsine hizmet et, 3'ten az hata yap, toplam Shift süresi **en fazla 35 sn** olsun. Örnek: yukarıdaki doğru eylemler, her müşteriye 1–2 sn Shift. |
| **Değişti — "The shift changed you"** | "Morning" ile aynı koşullar, ama toplam Shift süresi **35 sn'nin üstünde** olsun. Örnek: her müşteriye 3 sn civarı Shift (14 × 3 = 42 sn). Ötekilerde 5 sn'ye yaklaşmamak ve uzun boylu müşteride (11) Shift'i hemen bırakmak gerekir. Son sahnede oyuncunun gölgesi yoktur. |
| **Seni gördü — "It saw you"** | Fark Edilme göstergesi 1,0'a ulaşırsa (örneğin bir ötekiye 5 sn ya da uzun boylu müşteriye 1,5 sn bakmak), ya da uzun boylu müşteri (11) reddedilirse. |
| **Kovuldun — "You're fired"** | 3 hata yaparsan, ya da Hasan'a (14) Sat veya "Hand over the keys" dersen. |

Not bırakma yalnızca iyi sonlarda (Morning, Changed) çıkar. "It saw you" ve "You're fired" sonlarında not ekranı yoktur.

## Vardiya devri notu

1. **Ekran:** Gece "Morning" ya da "The shift changed you" ile bitince son ekranında, başlık ve metnin altında **"Leave a note for the morning shift"** (sabah vardiyasına not bırak) yazısı ve üç not düğmesi çıkar:
   - `[1]` The rules are real. Look when you must, never for long. And don't trust the cat after three. *(tek gerçek ipucu)*
   - `[2]` Quiet night. Nothing to report. The fridge is fine. Do not check the fridge.
   - `[3]` You'll see me tonight. I'll ask for a gevrek, like always. Please sell it to me.
2. **Nasıl bırakılır:** Düğmeye tıkla ya da `1` / `2` / `3` tuşuna bas. Bu tuşlar ekran açıldıktan sonraki ilk 1 saniye yok sayılır. Not seçmek zorunludur; seçilene kadar "Work another night" (bir gece daha çalış) düğmesi görünmez.
3. **Onay:** **"Note taped to the till."** (not kasaya yapıştırıldı) satırı çıkar. "Work another night" düğmesi tıklama, Enter ya da Space ile 1 sn sonra çalışır.
4. **Kayıt:** Notun metni değil anahtarı kaydedilir (`PlayerPrefs`, anahtar adı `nightshift.handoverNote`). WebGL'de bu kayıt tarayıcıda tutulur. Yalnızca son not saklanır; yeni not eskisinin üzerine yazılır. Kötü bir son önceki notu silmez.
5. **Sonraki oyunda:** Defter (`Tab` ya da üstteki "TAB: notebook" düğmesi) açılınca, 8. kuralın altında **"Previous shift's note"** (önceki vardiyanın notu) başlığıyla görünür. Aynı oturumda "Work another night" sonrasında hemen, sayfa yenilendikten sonra da kayıttan yüklenerek görünür. Not, sonraki gecenin akışını değiştirmez.
