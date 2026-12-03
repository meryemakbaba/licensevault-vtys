# LicenseVault

BLM3001 Veritabanı Yönetim Sistemleri dönem projesi.
Meryem Akbaba (170425824) – Muhammet Ali Gedik (170423060)

Şirketlerin aldığı yazılım lisanslarını, müşterileri, tedarikçileri ve lisans bitiş bildirimlerini takip eden bir sistem. Veritabanı PostgreSQL 16, uygulama ASP.NET Core 8 MVC (Npgsql ile doğrudan SQL).

## Klasörler

```
sql/
  1_kurulum/          veritabanı, tablolar, indeks/görünüm/tetikleyiciler, ALTER'lar, örnek veriler
  2_normalizasyon/    normalizasyon öncesi tablolar ve önce/sonra karşılaştırma sorguları
  3_sorgular/         SELECT, rapor, UPDATE/DELETE, transaction, kısıt testleri, arşiv tablosu
  kurulum.sh          macOS / Linux kurulum
  kurulum.ps1         Windows kurulum
LicenseManagementSystem-main/   web uygulaması ve testleri
docs/
  er_diyagrami.png
  raporlar/           teslim edilen ara raporlar (PDF)
```

Dosyalar numara sırasıyla çalıştırılır.

## Veritabanını kurma

Terminalden:

```bash
PGUSER=postgres ./sql/kurulum.sh
```

Windows:

```powershell
.\sql\kurulum.ps1 -PgUser postgres
```

pgAdmin ile:

1. `postgres` veritabanında Query Tool açıp `sql/1_kurulum/01_veritabani.sql` çalıştırılır.
2. Sol menüde Databases yenilenir, `licensevault_db` seçilip yeni bir Query Tool açılır.
3. `1_kurulum` içindeki 02–05 dosyaları ve `2_normalizasyon/01_normalizasyon_oncesi_tablolar.sql` sırayla çalıştırılır.

`3_sorgular` klasöründeki dosyalar veriyi değiştirdiği için (güncelleme, silme) sunumda gösterilecekse kurulumdan sonra çalıştırılmalıdır. Veriyi ilk haline döndürmek için `licensevault_db`'de `sql/sifirla.sql` çalıştırılır, ardından 3. adım tekrarlanır.

## Uygulamayı çalıştırma

`LicenseManagementSystem-main/LicenseManagementSystem/appsettings.Development.json` içindeki bağlantı satırı kendi PostgreSQL kullanıcı adı ve şifrene göre düzenlenir (bu dosya git'e gönderilmez, şifreler burada kalır):

```json
"DefaultConnection": "Host=localhost;Port=5432;Database=licensevault_db;Username=postgres;Password=..."
```

```bash
dotnet run --project LicenseManagementSystem-main/LicenseManagementSystem
```

Giriş: `meryemakbaba` / `meryem23`

Sol menüdeki **SQL Raporları** sayfası rapor sorgularını ve sonuçlarını gösterir.
