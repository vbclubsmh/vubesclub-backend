# Vubes Club API

Vubes Club mobil uygulamasının (iOS) sunucu tarafı. ASP.NET Core 10, EF Core ve PostgreSQL ile tek uygulama, altı modül.

| | |
|---|---|
| Canlı adres | `https://api.vubesclub.com` (Nginx → `127.0.0.1:5080`) |
| Yerel adres | `http://localhost:5080` |
| Sağlık | `GET /health/live` |
| HTTP sözleşmesi | `Contracts/mobile.openapi.json` |
| Veritabanı şeması | `Database/Schema.sql` |
| Ekran ↔ tablo haritası | [`Mobil-Backend-Mimarisi.md`](Mobil-Backend-Mimarisi.md) |
| Sunucu, SSH, veritabanı, Rider | [`../../docs/`](../../docs/altyapi.md) |

## Modüller

| Modül | Sorumluluk |
|---|---|
| `Identity` | Üyelik başvurusu, OTP girişi (e-posta), oturum, profil, avatar, iletişim değişikliği |
| `Catalog` | Etkinlikler, filtreler, kaydedilenler, etkinlik detayı ve galeri |
| `Booking` | Kontenjan ayırma (hold), katılım kaydı, QR katılım kartı, onay e-postası |
| `Payments` | Ödeme adaptör sınırı (`IPaymentGateway`), sağlayıcı bildirimi, iade |
| `Community` | PT profilleri, takip, tanışma isteği, puanlama, Club akışı |
| `Field` | Etkinlik içi check-in ve canlı harita (konum paylaşımı) |

Kod düzeni: `Modules/<Modül>/` (servis, uç nokta, `Entities/`), `Contracts/<Modül>/` (istek ve yanıt modelleri), `Infrastructure/` (veritabanı, oturum, HTTP hattı), `Database/` (SQL dosyaları), `Tests/` (kabul testleri).

## Yerel çalıştırma

PostgreSQL yerelde `127.0.0.1:5432` üzerinde çalışmalı. Geliştirme bağlantısı `appsettings.Development.json` içindeki `vubes_mobile_dev` veritabanıdır. Veritabanını bir kez oluştur, sonra proje klasöründe:

```bash
ASPNETCORE_ENVIRONMENT=Development ~/.dotnet/dotnet run -- --migrate --seed-demo
ASPNETCORE_ENVIRONMENT=Development ~/.dotnet/dotnet run --launch-profile VubesClub.Api
```

`--migrate` şemayı uygular, `--seed-demo` örnek içeriği yükler (tekrarlanabilir, mevcut üyelikleri çoğaltmaz). Development'ta açılışta örnek etkinlik tarihleri bugüne taşınır. Fiziksel iPhone için iOS tarafında `VUBES_API_BASE_URL` telefonun erişebildiği adrese ayarlanır.

## Yapılandırma

| Anahtar | Anlamı |
|---|---|
| `ConnectionStrings:Club` | PostgreSQL bağlantısı |
| `Security:OtpKey` | OTP özet anahtarı, en az 32 UTF-8 bayt |
| `Identity:AllowFixedOtp` | Sabit OTP `1111` demo modu |
| `Identity:FixedOtpPhones` | Sabit OTP'nin geçerli olduğu numaralar. Liste boşsa mod tüm numaralara açılır, boş bırakma. |
| `Mail:SmtpHost`, `SmtpPort`, `User`, `Password`, `From`, `ReplyTo` | OTP ve onay e-postaları |
| `Media:AvatarRoot` | Avatar dosyaları dizini |

Gerçek değerler repoda tutulmaz. Prod'da `/etc/vubes/api.env` dosyasındadır (ASP.NET Core `Anahtar__Alt` biçimi). Yerelde `appsettings.Development.json` yalnız geliştirme değerleri içerir.

## Giriş ve ödeme davranışı

- **Giriş:** Mevcut üye GSM ile OTP ister, kod 6 hanedir, 15 dakika geçerlidir ve e-posta ile gönderilir. SMS sağlayıcısı henüz bağlı değildir. Giriş yalnız `member.status = active` üyeye oturum açar, üyeliği Studio onaylar.
- **Demo OTP:** `Identity:AllowFixedOtp` açıkken yalnız `FixedOtpPhones` listesindeki numaralar `1111` ile doğrulanır.
- **Katılım:** `POST /booking-holds` yer ayırır (10 dakika). Ücretsiz katılımda kayıt ödemesiz kesinleşir. Ücretli akışta `IPaymentGateway` kullanılır. Development'ta test adaptörü, üretimde sağlayıcı yapılandırılana kadar tahsilat başlatma `503` döner.
- **Medya:** Görseller `/media/...` yolundadır. Yerelde `wwwroot/media`, sunucuda `/var/lib/vubes/media`.

## Doğrulama

`Tests/VubesClub.Verification.csproj` gerçek HTTP hattı ve ayrı PostgreSQL şeması üzerinde kabul senaryolarını çalıştırır. Veritabanı adı `_test` ile bitmelidir; her çalışma kendi geçici şemasını temizler.

```bash
VUBES_VERIFY_POSTGRES='Host=127.0.0.1;Database=vubes_mobile_acceptance_test' ~/.dotnet/dotnet run --project Tests/VubesClub.Verification.csproj -c Release
```

## Yayın

```bash
bash scripts/deploy-api.sh
```

Derler, sunucuya gönderir, `--migrate` çalıştırır, servisi yeniden başlatır ve sağlık kontrolü yapar. Migration prod şemasını değiştirdiği için yayından önce onay alınır. Ayrıntı ve sunucu yapısı: [`../../docs/altyapi.md`](../../docs/altyapi.md).

## Veritabanına bakmak

Prod veritabanı yalnız sunucunun `127.0.0.1` adresinde dinler. Rider ile SSH tüneli ve salt okunur kullanıcı üzerinden bağlanılır: [`../../docs/rider-baglanti.md`](../../docs/rider-baglanti.md).
