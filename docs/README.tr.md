# Purifier 4 Controller

Xiaomi Smart Air Purifier 4’ü Windows 11’de saatin yanındaki simgeden kontrol et. Fan hızını değiştir, hava kalitesini kontrol et veya oda sıcaklığını görev çubuğunda gör.

[Windows sürümünü indir](https://github.com/ElectusANK/Purifier4Controller/releases/download/v1.0.2/Purifier4Controller-v1.0.2.exe) · [Token alma](#token) · [English](../README.md)

## Başlangıç

Bu sürüm yalnızca **Xiaomi Smart Air Purifier 4** (`zhimi.airp.mb5`) modelini destekler.

1. `Purifier4Controller-v1.0.2.exe` dosyasını indirip çalıştır. Kurulum gerekmez.
2. İlk ekranda **Language** listesinden **Türkçe**’ye geç. Dili daha sonra ayarlardan da değiştirebilirsin.
3. Bilgisayar ile hava temizleyiciyi aynı ev ağına bağla. Bilgisayarda Ethernet veya Wi-Fi kullanabilirsin.
4. Xiaomi Home’da cihazı aç. **⋯ → Daha fazla cihaz bilgisi → Cihaz ağı** bölümünden yerel IP adresini bul.
5. **Cihaz bağlantısı** ekranına IP adresini ve [32 karakterli cihaz tokenini](#token) gir.
6. Bilgileri kaydetmek istersen **Bu Windows hesabında şifreli sakla** seçeneğini aç.
7. **Bağlan**’a bas. Uygulama bilgileri kaydetmeden önce cihaz modelini doğrular.

<a id="token"></a>
## Cihaz tokeni nasıl alınır?

Tokeni bulmak için Piotr Machowski’nin [Xiaomi Cloud Tokens Extractor](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor) aracını kullanabilirsin.

1. Aracın [sürümler sayfasından](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor/releases/latest) `token_extractor.exe` dosyasını indirip çalıştır.
2. QR koduyla giriş için `q` yazıp Enter’a bas. Bilgisayardaki kodu telefonunla tara ve Xiaomi oturumunu onayla.
3. Xiaomi Home’da kullandığın bölgeyi gir. Tüm bölgeleri kontrol etmek için alanı boş bırakıp Enter’a bas.
4. **MODEL** alanında `zhimi.airp.mb5` yazan kaydı bul. **IP** adresini Xiaomi Home ile karşılaştır. Birden fazla cihazın varsa **ID** değerini de kontrol et.
5. **TOKEN** alanındaki 32 karakteri kopyalayıp Purifier 4 Controller’da **Cihaz tokeni** alanına yapıştır.

## Kullanım

- **Panel** — Saatin yanındaki simgeye sol tıkla. Sağ tıklayınca hızlı komutlar ve **Çıkış** görünür.
- **Fan hızı** — Auto veya üç kademeden birini seç. ♡ düğmesi cihazda kayıtlı manuel hızı kullanır.
- **Negatif iyon** — Cihaz açıkken iyon özelliğini açıp kapatabilirsin.
- **Ölçümler** — Panel açıldığında ve açık kaldığı sürece 30 saniyede bir yenilenir. Ayarları açtığında devam eden ölçümler tamamlanır. Modern görünümde renk PM2.5 değerine göre değişir.
- **Görünüm** — Ayarlardan Modern veya Minimal’i seç. Panel Windows’un açık veya koyu temasını izler.

## Sıcaklık birimi

**Ayarlar → Sıcaklık** bölümünden °C veya °F seç. Seçim panele, simge ipucuna ve görev çubuğuna hemen yansır.

## Görev çubuğunda sıcaklık

**Görev çubuğunda göster** seçeneğini aç. Kaydırıcıyı sürükle veya **Soldan uzaklık** alanına bir değer girip **Kaydet**’e bas. Üst sınır ekran genişliğine ve Windows ölçeğine göre değişir. Böylece göstergeyi bildirim alanının hemen soluna da taşıyabilirsin. Gösterge ana ekranın alt görev çubuğunu izler ve tam ekran uygulamalarda gizlenir.

Panel gizliyken gösterge beş dakikada bir yalnızca sıcaklığı okur. Cihaz bekleme modunda sıcaklık bildirmeye devam ederse değer güncellenir.

## Bağlantı sorunları

- **Sarı gösterge** — Panel son bilinen durumu gösteriyor. Güncel durumu görmek için **Yenile**’ye bas.
- **Zaman aşımı** — Xiaomi Home’da IP adresini kontrol et. Konuk ağı cihazların birbirine erişmesini engelleyebilir.
- **Geçersiz token** — Model ve IP adresinin aynı kayda ait olduğunu kontrol et. Cihazı yeniden eşleştirdiysen token değişmiş olabilir.
- **Farklı ölçümler** — Cihaz ekranı ve uygulama değerleri farklı zamanlarda yenileyebilir veya yuvarlayabilir.

## Kaldırma

**Ayarlar → Uygulamayı kaldır → Kaldır** ile bu kopyayı, kayıtlı verileri ve Windows başlangıç kaydını silebilirsin. Cihazın ayarları, dışa aktardığın günlükler ve diğer EXE kopyaları korunur.

Yalnızca kayıtlı IP ve tokeni silmek için **Cihaz bağlantısı → Kayıtlı tokeni sil** seçeneğini kullan.

<details>
<summary>Yerel dosyalar, günlük ve başlangıç ayarı</summary>

Uygulama dosyalarını `%LOCALAPPDATA%\Purifier4Controller` klasöründe tutar.

| Dosya | İçerik |
| --- | --- |
| `connection.dat` | Windows hesabına özel şifrelenmiş IP ve token |
| `appearance.ini` | Dil, görünüm ve sıcaklık birimi |
| `taskbar.ini` | Sıcaklık göstergesinin konumu |
| `session.log` | Son oturumun İngilizce günlüğü, sıcaklıklar °C cinsinden |

Uygulamayı yeniden açtığında günlük yenilenir. Saklamak için **Ayarlar → Günlük → Kopyasını kaydet (.txt)** seçeneğini kullan.

**Windows ile başlat**, `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` altındaki `Purifier4Controller` kaydını ekler veya kaldırır. Kaldırma sırasında PowerShell, uygulama kapandıktan sonra EXE’yi doğrulayıp siler.

</details>

## Kaynaktan derleme

Proje klasöründe PowerShell açıp `.\build.cmd test` çalıştır. Bu komut `bin\Purifier4Controller-v1.0.2.exe` dosyasını oluşturur ve çevrimdışı testleri çalıştırır. Yalnızca derlemek için `.\build.cmd` yeterli.

[MIT lisansı](../LICENSE) · [Güvenlik](../SECURITY.md) · Xiaomi ile resmî bağlantısı olmayan bağımsız bir projedir.
