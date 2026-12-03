# ![](https://upload.wikimedia.org/wikipedia/commons/thumb/4/46/Diyanet_%C4%B0%C5%9Fleri_Ba%C5%9Fkanl%C4%B1%C4%9F%C4%B1_yeni_logo.svg/64px-Diyanet_%C4%B0%C5%9Fleri_Ba%C5%9Fkanl%C4%B1%C4%9F%C4%B1_yeni_logo.svg.png) Diyanet Namaz Vakitleri 

Merhaba. Ben Kamil KIRDI. Yazılım dünyasına 2005 yılında klasik asp ile başladım. 2015 yılına kadar kendi çapımda bir hobi olarak sürdürdüğüm çalışmalarıma bu yıldan sonra .Net ve C# teknolojileri, veri tabanı tarafında ise MsSql server ve SQL Server Reporting Services ve Analysis Services teknolojileri ile  projelerin geliştirildiği (şuanda PostgreSql’e de geçilmiştir), proje ve kullanıcı sayısının hatrı sayılır ölçüde fazla olduğu Diyanet İşleri Başkanlığı yazılım ekibinde devam ettim. 2022 yılından itibaren ise Din İşleri Yüksek Kurulunda .Net Core, C#, Angular, PostgreSql ve Sql Server teknolojileri ile uygulamalar geliştirmekte ve mevcut uygulamalara destek vermekteyim.

[Diyanet İşleri Başkanlığı](https://www.diyanet.gov.tr/) namaz vakitleri; [Din İşleri Yüksek Kurulu](https://kurul.diyanet.gov.tr/) Üye ve Uzmanları tarafından, İslam dininin kuralları çerçevesinde sınırı çizilmiş olan kurallar çerçevesinde, Vakit Hesaplama Uzmanı ve Astronomlar tarafından gerekli teknik aletlerin yanı sıra gözlemler ile bilimsel ve dini olarak hesaplanmaktadır. Hesaplanan namaz vakitlerinin, geliştiricilerin erişimine [https://awqatsalah.diyanet.gov.tr](https://awqatsalah.diyanet.gov.tr/index.html) adresinden bir api aracılığıyla açmamızla birlikte ilgili Api servisinin etkin ve nasıl kullanılacağına yönelik bu örnek çalışmayı yapmış bulunmaktayım. 

Uygulama API servisi olarak tasarlanmıştır. Yazılım dili olarak C# ile yazılmıştır. Ortam olarak ise açık kaynak yapıya sahip .Net Core  teknolojisi kullanılmıştır. Ayrıca uygulama geliştirme sürecinde SOLID kurallarına riayet edilmiş, tasarım deseni olarak Repository Pattern kullanılarak bütün bağımlılıklar soyut bir yapıya kavuşturulmuştur. Uygulama varsayılan bir biçimde Exception Handler mekanizmasına sahiptir.

Yapmanız gereken tek şey bu projeyi kendi Github reponuza çekmek. Ardından size verilen kullanıcı adı ve şifreyi tanımlamak.

```json
"AwqatSalahSettings": {
    "ApiUri": "https://awqatsalah.diyanet.gov.tr/",
    "TokenLifetimeMinutes": "45",
    "RefreshTokenLifetimeMinutes": "15",
    "UserName": "",
    "Password": ""
}
```
> Not: `Awqat Salah Apisinin her bir endpointi için 5 istek hakkınız bulunuyor. Bu proje, tek bir hesapla çok sayıda istemciye hizmet verebilmek için sonuçları önbelleğe alır.`

> Güvenlik: Kullanıcı adı/şifreyi `appsettings.json` içine yazıp repoya göndermeyin. Ortam değişkeni (`AwqatSalahSettings__UserName`, `AwqatSalahSettings__Password`) veya `dotnet user-secrets` kullanın.

### Güvenlik modeli (önemli)

Bu servis **sizin Diyanet hesabınızın vekilidir**. Herkese açık internete kimlik doğrulaması olmadan çıkarırsanız, başkaları sizin 5 istek/endpoint kotanızı tüketebilir. Bu nedenle:

- Varsayılan ayarlar yerel geliştirme içindir (`ClientAuthSettings:Mode = None`). Herkese açık yayınlamadan önce `ApiKey` modunu açın ve hız sınırını açık tutun.
- Mobil uygulamalar anahtarı uygulamanın içine gömmemelidir (çıkarılabilir). Kendi arka uç servisiniz üzerinden bu API'yi çağırın.
- Bu servisin bellek içi önbelleği vardır. Birden fazla örnek (instance) çalıştırırsanız her örnek kendi önbelleğini ve kendi hız sınırını tutar; Diyanet kotası örnek sayısı kadar daha hızlı tükenir.
- `AllowedHosts` değerini (`appsettings.json`) kendi alan adınızla sınırlayın ve HTTPS arkasında çalıştırın.

### Ayarlar

Tüm ayarlar `appsettings.json` ya da ortam değişkeniyle verilebilir (`Bolum__Anahtar` biçimi).

#### 1) İstemci doğrulama (`ClientAuthSettings`)

Varsayılan `Mode = "None"`: kimlik doğrulama yok. `"ApiKey"` modunda her istek `X-Client-Id` ve `X-Api-Key` başlıklarını taşımalıdır. Anahtarlar yapılandırmada **düz metin olarak değil, SHA-256 özeti (hex, 64 karakter)** olarak tutulur.

```json
"ClientAuthSettings": {
    "Mode": "ApiKey",
    "Clients": [
      { "Id": "web", "KeyHash": "<SHA-256 hex>", "Scopes": [ "read" ] },
      { "Id": "ops", "KeyHash": "<SHA-256 hex>", "Scopes": [ "admin" ] }
    ]
}
```

- `read`: veri uçları. `admin`: ayrıca yönetim uçları (`admin`, `read` yetkisini de kapsar).
- Anahtar üretimi (en az 32 rastgele bayt kullanın):

```sh
# Linux/macOS/Git Bash
KEY=$(openssl rand -hex 32); echo "Anahtar: $KEY"; printf %s "$KEY" | openssl dgst -sha256 -hex
```
```powershell
# PowerShell 7+ (Windows PowerShell 5.1'de ToHexString yoktur)
$key  = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)).ToLower()
$hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding.UTF8.GetBytes($key))).ToLower()
"Anahtar: $key`nKeyHash: $hash"
```
```powershell
# Windows PowerShell 5.1 ve PowerShell 7+ (ToHexString kullanmaz)
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$buf = New-Object byte[] 32
$rng.GetBytes($buf)
$key = -join ($buf | ForEach-Object { $_.ToString('x2') })
$sha   = [Security.Cryptography.SHA256]::Create()
$hb    = $sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($key))
$hash  = -join ($hb | ForEach-Object { $_.ToString('x2') })
"Anahtar: $key`nKeyHash: $hash"
```

Anahtarı istemciye verin, `KeyHash` değerini yapılandırmaya yazın.

#### 2) Yönetim uçları (`MyApiClientSettings`)

`CacheController` (`ClearCache`, `GetCacheNames`) ve `QuotaController` yönetim uçlarıdır.

```json
"MyApiClientSettings": { "UserName": "", "SecretCode": "" }
```
- Boş bırakılırsa (ya da örnek değerler kalırsa) bu uçlar **kapalıdır** (404; kimlik doğrulama açıksa 403). Açmak için güçlü bir değer girin; istemci `UserName` ve `SecretCode` başlıklarını göndermelidir. `ApiKey` modunda `admin` yetkili bir istemci bu başlıklar olmadan da erişebilir.
- Önbellek temizleme artık **`POST`** veya **`DELETE /api/Cache/ClearCache`**. Eski `GET` hâlâ çalışır ama kullanımdan kalkmıştır (`Deprecation` başlığı ve günlük uyarısı üretir) ve sonraki sürümde kaldırılacaktır.

#### 3) Hız sınırı (`RateLimitSettings`)

```json
"RateLimitSettings": {
    "Enabled": true,
    "PartitionByIp": true,
    "ReadPermitLimit": 30, "ReadWindowSeconds": 60,
    "HeavyPermitLimit": 3, "HeavyWindowSeconds": 60
}
```
Kayan pencere uygulanır. Doğrulanmış istemci varsa anahtar `client:{id}|ip:{adres}` olur; `PartitionByIp: true` iken aynı istemci kimliğini paylaşan kullanıcılar birbirinin kotasını tüketmez ve tek IP'den toplu çekim engellenir. `PartitionByIp: false` yalnızca istemci kimliğine göre ayırır (önerilmez). `Yearly` ve yönetim uçları "Heavy" kategorisindedir. Aşımda `429` ve `Retry-After` döner. Ters vekil (reverse proxy) arkasındaysanız `ForwardedHeadersSettings` ayarını yapın; aksi halde tüm istemciler tek IP görünür.

#### 4) Şehir/ülke kısıtı ve doğrulama (`PlaceSettings`)

```json
"PlaceSettings": {
    "ValidateCityIds": true,
    "AllowedCountryIds": [],
    "AllowedCityIds": []
}
```
- `ValidateCityIds`: Geçersiz `cityId` istekleri Diyanet'e gitmeden `400` ile reddedilir (kota korunur). Liste alınamazsa ve kısıt yoksa istek engellenmez. Listede olmayan geçerli bir kimlik görürseniz `false` yapın.
- `AllowedCountryIds` / `AllowedCityIds` **isteğe bağlıdır**; boşken her şeye izin verilir. Doldurulursa `Place` uçları da bu kümeye göre filtrelenir ve kapsam dışı şehirler reddedilir (kapsam çözülemezse güvenli tarafta kalınır). Örnek: yalnızca Türkiye için `"AllowedCountryIds": [ 2 ]`.
- `Place/States/{countryId}`, `Place/Cities/{stateId}` ve ilgili V2 uçları, kapsam dışı bir ülke ya da eyalet kimliğinde Diyanet'e gitmeden boş liste döner.

#### 5) Namaz vakti türetme (`PrayerTimeSettings`)

```json
"PrayerTimeSettings": { "DeriveDailyAndWeeklyFromMonthly": true, "EnableYearlyEndpoint": false }
```
`Daily` ve `Weekly` yanıtları önbellekteki `Monthly` verisinden üretilir; böylece şehir başına tek upstream isteği yeterli olur. Türetilemezse upstream çağrısına dönülür. Eski davranış için `false` yapın.

`EnableYearlyEndpoint` varsayılan olarak `false`tır: `POST /api/AwqatSalah/Yearly` bu durumda `404` döner ve yalnızca `admin` kapsamlı istemciler çağırabilir. Rastgele tarih aralığı, Diyanet'in 5 istek/endpoint kotasını hızla tüketebildiği için genel erişime açmadan önce bunu bilerek değiştirin.

#### 6) CORS ve proxy (`CorsSettings`, `ForwardedHeadersSettings`)

```json
"CorsSettings": { "AllowedOrigins": [] },
"ForwardedHeadersSettings": { "Enabled": false, "KnownProxies": [], "KnownNetworks": [] }
```
- `AllowedOrigins`: `["*"]` herkese açar, liste verirseniz yalnızca onlara izin verilir. Production ortamında boş liste = CORS kapalı.
- `Enabled: true` yapıp güvendiğiniz proxy IP'lerini (`KnownProxies`) veya ağlarını (`KnownNetworks`, CIDR) yazın. Güvenilir olmayan kaynaktan gelen `X-Forwarded-*` başlıkları dikkate alınmaz.

#### 7) Önbellek (`CacheSettings`)

`MaxEntries` önbellekteki en fazla kayıt sayısıdır (varsayılan 50000). Bir şehir için aylık veri yaklaşık 30 KB bellek tutar; `Daily`/`Weekly` türetildiği için ek maliyet yoktur. Kaç şehre hizmet vereceğinize göre belleği planlayın (örn. 1000 şehir ≈ 30 MB). Başarısız/boş sonuçlar için ayrı ve sınırlı bir negatif önbellek kullanılır; böylece geçersiz istekler gerçek verileri dışarı itmez.

#### 8) Loglama (`SerilogSettings`)

Serilog varsayılan olarak **kapalıdır**; loglar .NET'in varsayılan sağlayıcısına gider ve seviyeleri `Logging` bölümünden okunur. Açmak isteyenler:

```json
"SerilogSettings": {
    "Enabled": false,
    "Sink": "Seq",
    "SeqServerUrl": "http://localhost:5341",
    "FilePath": "logs/awqatsalah-.log"
}
```
- `Enabled: true` ile açılır. Seviye Warning ve üzeridir (Microsoft/System kaynaklı loglar dahil); 4xx yanıtlar Warning, 5xx yanıtlar ve yakalanmamış hatalar Error olarak yazılır.
- `Sink: "Seq"`: loglar `SeqServerUrl` adresindeki [Seq](https://datalust.co/seq) sunucusuna gider. Yerelde denemek için Seq'i çalıştırıp adresini (`http://localhost:5341`) verin.
- `Sink: "File"`: loglar `FilePath` dosyasına yazılır. Dosyalar günlük döner ve son 30 gün tutulur. `logs/` klasörünü `.gitignore`'a eklemeyi unutmayın.
- Başlıklar, istek gövdesi ve API anahtarı loglara **yazılmaz**.

---------------------------------------------

## Diyanet Awqat Salah

Hello. I'm Kamil KIRDI. I started the software world in 2005 with classic asp. I continued my work as a hobby until 2015, and after this year, projects were developed with .Net and C# technologies, and on the database side with MsSql server and SQL Server Reporting Services and Analysis Services technologies (currently PostgreSql has also been used), the number of projects and users. I continued in the software team of the Presidency of Religious Affairs, which is considerably more. Since 2022, I have been developing applications and supporting existing applications with .Net Core, C#, Angular, PostgreSql and Sql Server technologies at the High Council of Religious Affairs.

Prayer times of the [Presidency of Religious Affairs](https://www.diyanet.gov.tr/) are calculated scientifically and religiously by the Members and Experts of the [High Council of Religious Affairs](https://kurul.diyanet.gov.tr/), within the framework of the rules of the Islamic religion, by the Time Calculator Specialist and Astronomers, as well as the necessary technical tools, as well as observations. 
I have made this case study on how to use the relevant Api service effectively, after we opened the calculated prayer times to developers' access via an API at [https://awqatsalah.diyanet.gov.tr](https://awqatsalah.diyanet.gov.tr/index.html).

The application is designed as an API service. It is written in C# as the programming language. As the environment, .Net Core technology with open source structure was used. In addition, SOLID rules were complied with during the application development process, and all dependencies were made abstract by using Repository Pattern as the design pattern. The application has the Exception Handler mechanism by default.

All you have to do is pull this project to your own Github repo and configure the username and password given to you.

```json
"AwqatSalahSettings": {
    "ApiUri": "https://awqatsalah.diyanet.gov.tr/",
    "TokenLifetimeMinutes": "45",
    "RefreshTokenLifetimeMinutes": "15",
    "UserName": "",
    "Password": ""
}
```
> Note: `Remember, you have 5 requests for each endpoint of the Awqat Salah API. This project caches results so that a single account can serve many clients.`

> Security: Do not commit the username/password to `appsettings.json`. Use environment variables (`AwqatSalahSettings__UserName`, `AwqatSalahSettings__Password`) or `dotnet user-secrets`.

### Security model (important)

This service is **a proxy for your Diyanet account**. If you expose it to the public internet without authentication, others can burn your 5-requests-per-endpoint quota. Therefore:

- Defaults target local development (`ClientAuthSettings:Mode = None`). Before publishing, enable `ApiKey` mode and keep rate limiting on.
- Mobile apps must not embed the key (it can be extracted). Call this API through your own backend.
- The cache and rate limiter are in-memory. With multiple instances each keeps its own state, so the upstream quota is consumed faster.
- Restrict `AllowedHosts` to your own domain and run behind HTTPS.

### Settings

All settings can be given in `appsettings.json` or as environment variables (`Section__Key`).

- **`ClientAuthSettings`**: `Mode` is `None` (default) or `ApiKey`. In `ApiKey` mode every request must send `X-Client-Id` and `X-Api-Key`. Keys are stored as **SHA-256 hex hashes**, never in plain text; scopes are `read` and `admin` (`admin` implies `read`). Generate a key with at least 32 random bytes (see the shell snippets in the Turkish section above, or `openssl rand -hex 32`) and put only its hash into `KeyHash`.
- **`MyApiClientSettings`**: protects admin endpoints (`ClearCache`, `GetCacheNames`, `Quota`). Empty values (or the sample placeholders) keep them **closed**. Clients send `UserName` and `SecretCode` headers; in `ApiKey` mode an `admin` client does not need them. Cache clearing is now `POST` or `DELETE /api/Cache/ClearCache`; the old `GET` still works but is deprecated (sends a `Deprecation` header, logs a warning) and will be removed in the next version.
- **`RateLimitSettings`**: sliding-window limits keyed by authenticated client **and IP** (`PartitionByIp: true`, default), or by IP alone for anonymous requests. Defaults: 30 read requests / 60 s, 3 heavy requests / 60 s; `429` with `Retry-After` on excess. Configure `ForwardedHeadersSettings` when behind a reverse proxy.
- **`PrayerTimeSettings:EnableYearlyEndpoint`**: `false` by default. `POST /api/AwqatSalah/Yearly` returns `404` unless enabled or the caller has the `admin` scope, to protect the upstream quota.
- **`PlaceSettings`**: `ValidateCityIds` rejects unknown `cityId` values before they reach Diyanet (set `false` if a valid ID is missing from the list). `AllowedCountryIds` / `AllowedCityIds` are **optional**; when empty everything is allowed, otherwise Place endpoints are filtered and out-of-scope cities are rejected.
- **`PrayerTimeSettings`**: `DeriveDailyAndWeeklyFromMonthly` (default `true`) builds `Daily`/`Weekly` from the cached `Monthly`, so one upstream request per city is enough; it falls back to the upstream call if derivation fails.
- **`CorsSettings`** / **`ForwardedHeadersSettings`**: `AllowedOrigins` (`["*"]`, a list, or empty = CORS off in Production); enable forwarded headers only with explicit `KnownProxies` / `KnownNetworks` (CIDR).
- **`CacheSettings`**: `MaxEntries` (default 50000). Monthly data for one city is roughly 30 KB, so plan memory by the number of cities you serve (≈ 30 MB per 1000 cities). Failed/empty lookups use a separate bounded negative cache so invalid requests cannot evict real data.
- **`SerilogSettings`**: Serilog is **off** by default (`Enabled: false`); otherwise logs go to the default .NET provider. When `Enabled: true`, the level is Warning and above (4xx → Warning, 5xx and unhandled exceptions → Error). `Sink` is `"Seq"` (sends to `SeqServerUrl`, default `http://localhost:5341`) or `"File"` (writes to `FilePath`, daily rolling, 30 files kept). Headers, request bodies and API keys are never logged. Add `logs/` to `.gitignore` when using the file sink.

## License
MIT

I hope you say that. Allah bless you.
