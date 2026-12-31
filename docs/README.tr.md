# Purifier 4 Controller v1.0.1

Windows 11 • Xiaomi Smart Air Purifier 4 • zhimi.airp.mb5

[English](../README.md) · [Windows sürümünü indir](https://github.com/ElectusANK/Purifier4Controller/releases/download/v1.0.1/Purifier4Controller-v1.0.1.exe) · [Token alma](#token)

Bu bağımsız proje yalnızca `zhimi.airp.mb5` modelini destekler. Xiaomi ile resmî bir bağlantısı yoktur.

## Başlangıç

1. Eski sürüm çalışıyorsa saat yanındaki simgeye sağ tıklayıp **Çıkış** seç. Saklamak istediğin günlüğü önce dışa aktar.
2. EXE’yi yazma iznin olan kalıcı bir klasöre koyup aç. Program taşınabilirdir. Windows 11’in .NET Framework 4.8 veya 4.8.1 bileşenini kullanır.
3. İlk kurulum İngilizce açılır. **Language** listesinin ikinci seçeneği **Türkçe**. Kayıtlı bağlantıyla açılıyorsa dil listesine dişli simgesinden ulaşabilirsin.
4. Gerekirse **Cihaz bağlantısı** ekranında cihazın yerel IPv4 adresini ve 32 onaltılık karakterli miIO tokenini gir. Telefonda IP adresi için Xiaomi Home içindeki cihaz ayarlarından **Daha fazla cihaz bilgisi → Cihaz ağı** bölümüne bak. Tokeni yalnızca uygulamaya gir.
5. **Bağlan** düğmesi yerel bağlantıyı sınar. Bilgiler ancak başarılı bağlantıdan sonra ve saklama açıkken kaydedilir. IP ve token aynı Windows kullanıcısı için DPAPI ile şifrelenir. Kayıtlı bağlantıyı silmek için **Kayıtlı tokeni sil** seçeneğini kullan.

Bilgisayar Ethernet, hava temizleyici Wi-Fi üzerinden aynı yerel ağa bağlanabilir. Aralarında UDP 54321 trafiğine izin verilmesi gerekir. Cihazın modelini ilk bağlantıda doğrular. Başka bir model veya geçersiz yanıt alırsa komut göndermez. Ağ taraması, Xiaomi hesabıyla giriş, bulut bağlantısı veya güncelleme servisi yoktur.

Önceki v0.9 sürümleriyle aynı Windows kullanıcı klasörünü kullanır. Sakladığın bağlantıyı kullanmak istiyorsan eski uygulamada verileri silme. Windows ile başlat açıksa ve EXE adı veya konumu değiştiyse v1.0.1’de seçeneği kapatıp tekrar aç. Bu işlem başlangıç kaydını güncel dosyaya yöneltir.

<a id="token"></a>
## Cihaz tokeni nasıl alınır?

Elinde token varsa bu adımı atla. Yalnızca sana ait veya yönetmeye yetkili olduğun cihaz için işlem yap. Tokeni parola gibi koru.

[Piotr Machowski’nin Xiaomi Cloud Tokens Extractor aracı](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor) ayrı bir projedir. Xiaomi hesabına erişir ve **hesaptaki diğer cihazların bilgilerini de** gösterebilir. Kaynağı ve güncel açıklamaları inceleyip güveniyorsan kullan. Denetleyiciye bu aracı dahil etmedik. Ekran paylaşımını, ekran kaydını ve pano eşitlemeyi kapalı tut.

1. Xiaomi Home’da temizleyiciyi aç. **⋯ → Daha fazla cihaz bilgisi → Cihaz ağı** altında IP adresini kontrol et.
2. Windows için aracın [geliştiriciye ait sürüm sayfasından](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor/releases/latest) `token_extractor.exe` dosyasını bul. Sürümdeki talimatları kontrol et.
3. Giriş yöntemi sorulduğunda `q` yazıp Enter’a bas. Yalnızca kendi bilgisayarında az önce başlattığın oturumun QR kodunu tara. Telefonda açılan Xiaomi oturum isteğini kontrol et. Tanımadığın bir konum veya beklenmedik bir istek varsa iptal et.
4. Sunucu sorusunda bölgeyi biliyorsan seç. Boş bırakıp Enter’a basarsan araç mevcut sunucuları kontrol eder. Listede aynı hesapla ilişkili farklı bölge kayıtları çıkabilir. Bu işlem çevredeki Wi-Fi cihazlarını taramaz.
5. **MODEL** alanında `zhimi.airp.mb5` satırını bul. İsim ve **IP** bilgilerini Xiaomi Home ile karşılaştır. Birden fazla eşleşme varsa uygulamadaki **Cihaz Kimliği** ile **ID** değerini kendi ekranında karşılaştır. Emin değilsen devam etme.
6. Yalnızca o kaydın 32 onaltılık karakter içeren **TOKEN** değerini denetleyicideki **Cihaz tokeni** alanına gir. **BLE KEY**, **ID**, MAC ve Xiaomi parolası bu alana girilmez. Aracı kapat. Kopyaladıysan panoyu ve Win+V geçmişindeki ilgili kayıtları temizle.

QR kodunu, terminal çıktısını, tokeni veya ayar dosyalarını kimseye gönderme. Bağlantı hatasında IP değişmiş olabilir. Konuk ağı ve cihaz izolasyonunu kontrol et. Modemden internete port açma.

## Kullanım

- Tepsi simgesine sol tıklayınca panel açılır. Dışarı tıklama, çarpı ve Esc paneli gizler. Sağ tıklayınca hızlı komutlar ve **Çıkış** görünür.
- Varsayılan görünüm Modern. Ayarlar’da Minimal veya Modern seçilebilir. Panel Windows uygulama renk modunu, görev çubuğundaki yazı Windows sistem renk modunu izler.
- **Cihaz** anahtarı gücü, **Negatif iyon** anahtarı iyon özelliğini değiştirir. Kalp, cihazın mevcut manuel hızını kullanır. Kayıtlı hız değiştirilmez. Üç kademe ayrı ayrı seçilebilir. Uyku modu telefondan seçildiğinde panelde gösterilir.
- Modern görünümde renk PM2.5 ölçümüne bağlıdır. Uygulamanın kullandığı görsel aralıklar 0–20, 20 üzeri–35, 35 üzeri–55 ve 55 üzeridir (µg/m³). Bu renkler bir sağlık tavsiyesi veya resmî hava kalitesi endeksi değildir.
- Ana panel açılınca ve açık kaldığı sürece 30 saniyede bir yenilenir. Güç, mod, gerekiyorsa kademe ve iyon önce okunur. Ardından PM2.5, sıcaklık ve nem sırayla gelir. Cihaz kapalıysa panel son ölçümleri temizler. Panel gizlenince başlamış işlem tamamlanabilir.
- Mod seçimi hemen gösterilir ve cihazdan doğrulanır. Farklı moda geçerken en fazla beş saniyelik bilgi kullanılabilir. Aynı düğmeye yeniden basıldığında durum tekrar okunur. Hızlı seçimlerde son istek önceliklidir.
- Sarı durumda son bilinen değerler korunur. Yanıtı kaybolan yazma komutu tekrarlanmaz. Uygun okuma hatalarında iki saniye sonra tek okuma denenir. İşlem başarısız olursa yaklaşık yedi saniye sonra bir defalık salt okunur kontrol yapılabilir. **Yenile** ile elle de kontrol edebilirsin.
- **Ayarlar → Günlük** son oturumu açar veya TXT kopyası kaydeder. Günlükte istek ve işlem süreleriyle hata ayrıntıları İngilizce tutulur. Ham cihaz yanıtları, IP ve token yazılmaz. Yeni oturum eskisinin yerini alır.

## Sıcaklık birimi

**Ayarlar → Sıcaklık** bölümünde °C veya °F seç. Varsayılan °C’dir. Seçim kaydedilir ve panelde, tepsi ipucunda ve görev çubuğunda hemen uygulanır. Birim değişikliği cihaza komut göndermez. Günlükteki sıcaklık ölçümleri her zaman °C cinsindendir.

## Görev çubuğunda sıcaklık

- Gösterge isteğe bağlıdır. İlk açılışta kapalıdır. Etkinleştirince son sıcaklık kullanılır. Panel gizliyken beş dakikada bir yalnızca sıcaklık ölçümü istenir. İlk bağlantı için kimlik ve model kontrolü gerekebilir. Sıcaklık alınamazsa gösterge gizlenir.
- Kaydırıcı veya sayı kutusuyla 0–800 px arasında önizle. **Kaydet** veya sayı alanında Enter konumu saklar. Geri dönünce kaydedilmemiş konum iptal edilir. **Sıfırla** varsayılan 176 px değerini kaydeder. Uzaklık, ana ekranın sol kenarından Windows ölçeğine göre hesaplanır.
- Ana ekranın alt görev çubuğunu izleyen saydam, tıklamaları geçiren bir pencere kullanılır. Windows bu alanı ayırmadığı için diğer simgelerle çakışırsa konumu değiştir. Explorer içine kod yüklenmez. Tam ekran veya otomatik gizlenme algılandığında gösterge gizlenir. Masaüstü geçişlerinde Windows zamanlamasına göre kısa bir gecikme görülebilir.
- Boştaki pencere konumu kontrolü saniyede birdir. Odak ve konum değişimi sonrasında kısa takip yapılır. Bu kontroller ağ trafiği oluşturmaz. Özelliği kapatmak göstergeyi ve arka plan sıcaklık zamanlayıcısını durdurur.

## Kaldırma

**Ayarlar → Uygulamayı kaldır → Kaldır**. Onay ekranında varsayılan işlem İptal’dir. Kaldırma, geçerli kullanıcının başlangıç kaydını ve uygulamanın aşağıdaki dosyalarını temizler. Bunlar aynı klasörü kullanan eski sürümler tarafından da kullanılabilir.

- %LOCALAPPDATA%\Purifier4Controller\baglanti.dat
- %LOCALAPPDATA%\Purifier4Controller\appearance.ini
- %LOCALAPPDATA%\Purifier4Controller\sicaklik.txt
- %LOCALAPPDATA%\Purifier4Controller\son-oturum.log
- HKCU\Software\Microsoft\Windows\CurrentVersion\Run altındaki Purifier4Controller değeri

Veri klasörü yalnızca boşsa silinir. Çalışmakta olan EXE’nin silinmesi için bir defalık Windows PowerShell yardımcısı açılır. Yardımcı ana uygulamanın kapanmasını bekler, dosya içeriğinin SHA-256 özetini kontrol eder ve doğruladığı EXE’yi siler. Kalıcı yardımcı dosya, hizmet veya zamanlanmış görev kurmaz. Cihazın ayarları, dışa aktarılan günlükler, sistem günlükleri, diğer EXE kopyaları korunur.

PowerShell kullanımını sınırlayan bir sistem politikası, yazma izni veya açık bir dosya kaldırmayı engelleyebilir. Hata olursa dosya izinlerini kontrol et. Güvenlik özelliklerini devre dışı bırakma. Gerekirse uygulamadan çıkıp yalnızca yukarıdaki kayıtlarla çalıştırdığın EXE’yi elle kaldır.


## Kaynaktan derleme

Depo kökünde PowerShell açıp `.\build.cmd test` çalıştır. Çıktı `bin\Purifier4Controller-v1.0.1.exe` olur. Çevrimdışı kontroller gerçek cihaza bağlanmaz. Sadece derlemek için `.\build.cmd` yeterli. [MIT lisansı](../LICENSE) · [Güvenlik](../SECURITY.md)

Lisansı çevrimdışı görüntülemek için EXE’nin bulunduğu klasörde PowerShell açıp `.\Purifier4Controller-v1.0.1.exe --license` çalıştır.
