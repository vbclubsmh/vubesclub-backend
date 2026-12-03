# Backend API için ajan notları

Genel kurallar ve proje haritası: `../../AGENTS.md`. Sunucu ve veritabanı bilgisi kullanıcıya sorulmaz, şuradan okunur:

- `../../docs/altyapi.md` (SSH `vubes-test`, servisler, yayın, riskler)
- `../../docs/veritabani.md` (ortamlar, prod erişim kuralları, yedek)
- `../../docs/rider-baglanti.md` (Rider ile salt okunur prod bağlantısı)
- `../../docs/ajan-kurallari.md`

Bu depo ayrı git deposudur. Başlamadan `git status -sb` çalıştır. Gizli değer yazma.

## Hızlı komutlar

```bash
# Yerel çalıştır
ASPNETCORE_ENVIRONMENT=Development ~/.dotnet/dotnet run -- --migrate --seed-demo
ASPNETCORE_ENVIRONMENT=Development ~/.dotnet/dotnet run --launch-profile VubesClub.Api
# Doğrulama (veritabanı adı _test ile bitmeli)
VUBES_VERIFY_POSTGRES='Host=127.0.0.1;Database=vubes_mobile_acceptance_test' ~/.dotnet/dotnet run --project Tests/VubesClub.Verification.csproj -c Release
# Yayın (onay gerekir; migration prod şemasını değiştirir)
bash scripts/deploy-api.sh
```

Kod düzeni ve ekran↔tablo haritası: `README.md`, `Mobil-Backend-Mimarisi.md`.
