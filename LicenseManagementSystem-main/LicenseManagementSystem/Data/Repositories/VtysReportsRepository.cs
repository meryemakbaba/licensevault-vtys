using LicenseManagementSystem.ViewModels;
using Npgsql;

namespace LicenseManagementSystem.Data.Repositories
{
    public class VtysReportsRepository : IVtysReportsRepository
    {
        private readonly IDbConnectionFactory _factory;

        public VtysReportsRepository(IDbConnectionFactory factory) => _factory = factory;

        private static readonly (string Code, string Title, string Category, string Desc, string Sql)[] ReportSpecs =
        {
            (
                "SQL-01",
                "Tedarikçilere Göre Aktif Lisans Sayısı ve Yıllık Gelir",
                "JOIN + GROUP BY + HAVING",
                "Tedarikçilerin aktif lisans sayısını, toplam koltuk adedini ve yıllık liste tutarını hesaplar.",
                """
                SELECT pr.provider_name AS "Tedarikçi",
                       COUNT(l.license_id) AS "Aktif Lisans",
                       COALESCE(SUM(l.seat_count), 0) AS "Toplam Koltuk",
                       COALESCE(SUM(l.seat_count * p.annual_list_price), 0) AS "Yıllık Tutar (USD)"
                FROM providers pr
                JOIN products p ON p.provider_id = pr.provider_id
                JOIN licenses l ON l.product_id = p.product_id
                WHERE l.is_active = TRUE
                GROUP BY pr.provider_id, pr.provider_name
                HAVING COUNT(l.license_id) >= 1
                ORDER BY COUNT(l.license_id) DESC, COALESCE(SUM(l.seat_count * p.annual_list_price), 0) DESC;
                """
            ),
            (
                "SQL-02",
                "30 Gün İçinde Sona Erecek Aktif Lisanslar",
                "4 Tablo JOIN",
                "Müşteri, ürün ve tedarikçi tablolarını birleştirerek kritik yenileme listesini döner.",
                """
                SELECT l.license_id AS "ID",
                       c.customer_name AS "Müşteri",
                       pr.provider_name AS "Tedarikçi",
                       p.product_name AS "Ürün",
                       l.license_key AS "Lisans Anahtarı",
                       l.end_date AS "Bitiş Tarihi",
                       (l.end_date - CURRENT_DATE) AS "Kalan Gün"
                FROM licenses l
                JOIN customers c ON c.customer_id = l.customer_id
                JOIN products p ON p.product_id = l.product_id
                JOIN providers pr ON pr.provider_id = p.provider_id
                WHERE l.is_active = TRUE
                  AND l.end_date BETWEEN CURRENT_DATE AND (CURRENT_DATE + INTERVAL '30 days')
                ORDER BY l.end_date ASC;
                """
            ),
            (
                "SQL-03",
                "Birden Fazla Aktif Lisansa Sahip Kurumsal Müşteriler",
                "GROUP BY + HAVING",
                "Aktif lisans adedi 1'den fazla olan kurumsal müşterileri koltuk sayısına göre sıralar.",
                """
                SELECT c.customer_id AS "Müşteri ID",
                       c.customer_name AS "Müşteri Adı",
                       COUNT(l.license_id) AS "Aktif Lisans",
                       SUM(l.seat_count) AS "Toplam Koltuk"
                FROM customers c
                JOIN licenses l ON l.customer_id = c.customer_id
                WHERE l.is_active = TRUE
                GROUP BY c.customer_id, c.customer_name
                HAVING COUNT(l.license_id) > 1
                ORDER BY COUNT(l.license_id) DESC, SUM(l.seat_count) DESC;
                """
            ),
            (
                "SQL-04",
                "Süresi Dolmuş Ancak Hâlâ Aktif İşaretli Lisanslar",
                "4 Tablo JOIN + Tarih Filtresi",
                "Bitiş tarihi bugünden eski olduğu halde aktif görünen lisansları tespit eder.",
                """
                SELECT l.license_id AS "ID",
                       c.customer_name AS "Müşteri",
                       pr.provider_name AS "Tedarikçi",
                       p.product_name AS "Ürün",
                       l.end_date AS "Bitiş Tarihi",
                       EXISTS (SELECT 1 FROM mail_logs m
                               JOIN notification_types nt ON nt.notification_type_id = m.notification_type_id
                               WHERE m.license_id = l.license_id AND nt.code = 'EXPIRED') AS "Süre Doldu Maili"
                FROM licenses l
                JOIN customers c ON c.customer_id = l.customer_id
                JOIN products p ON p.product_id = l.product_id
                JOIN providers pr ON pr.provider_id = p.provider_id
                WHERE l.is_active = TRUE AND l.end_date < CURRENT_DATE
                ORDER BY l.end_date ASC;
                """
            ),
            (
                "SQL-05",
                "Müşteri İletişim Kanalları Dağılımı (1NF Doğrulaması)",
                "JOIN + GROUP BY + FILTER + HAVING",
                "1NF ayrıştırması sonrası her müşterinin atomik e-posta ve telefon adetlerini özetler.",
                """
                SELECT c.customer_name AS "Müşteri",
                       COUNT(ch.channel_id) AS "Toplam Kanal",
                       COUNT(*) FILTER (WHERE ch.channel_type = 'EMAIL') AS "E-posta",
                       COUNT(*) FILTER (WHERE ch.channel_type = 'PHONE') AS "Telefon"
                FROM customers c
                JOIN customer_contacts cc ON cc.customer_id = c.customer_id
                JOIN contact_channels ch ON ch.contact_id = cc.contact_id
                GROUP BY c.customer_id, c.customer_name
                HAVING COUNT(ch.channel_id) >= 2
                ORDER BY COUNT(ch.channel_id) DESC;
                """
            ),
            (
                "SQL-06",
                "Lisanslara Atanmış Yetkili Kişiler (2NF Doğrulaması)",
                "5 Tablo JOIN",
                "M:N license_assignments tablosunu müşteriler, ürünler ve kişilerle birleştirir.",
                """
                SELECT l.license_key AS "Lisans Anahtarı",
                       c.customer_name AS "Müşteri",
                       pr.provider_name AS "Tedarikçi",
                       p.product_name AS "Ürün",
                       cc.contact_name AS "Yetkili Kişi",
                       ch.channel_value AS "E-posta",
                       la.assignment_role AS "Rol"
                FROM license_assignments la
                JOIN licenses l ON l.license_id = la.license_id
                JOIN customer_contacts cc ON cc.contact_id = la.contact_id
                LEFT JOIN contact_channels ch ON ch.contact_id = cc.contact_id AND ch.channel_type = 'EMAIL' AND ch.is_primary
                JOIN customers c ON c.customer_id = l.customer_id
                JOIN products p ON p.product_id = l.product_id
                JOIN providers pr ON pr.provider_id = p.provider_id
                ORDER BY c.customer_name, l.license_id
                LIMIT 15;
                """
            ),
            (
                "SQL-07",
                "Bildirim Türlerine Göre Mail Başarı İstatistikleri (3NF #2)",
                "LEFT JOIN + GROUP BY + HAVING",
                "notification_types üzerinden gönderilen maillerin başarılı/hatalı oranlarını çıkarır.",
                """
                SELECT nt.code AS "Kod",
                       nt.title AS "Bildirim Türü",
                       COUNT(ml.mail_log_id) AS "Toplam",
                       COUNT(*) FILTER (WHERE ml.is_success = TRUE) AS "Başarılı",
                       COUNT(*) FILTER (WHERE ml.is_success = FALSE) AS "Başarısız"
                FROM notification_types nt
                LEFT JOIN mail_logs ml ON ml.notification_type_id = nt.notification_type_id
                GROUP BY nt.notification_type_id, nt.code, nt.title
                HAVING COUNT(ml.mail_log_id) > 0
                ORDER BY COUNT(ml.mail_log_id) DESC;
                """
            ),
            (
                "SQL-08",
                "Başarısız SMTP Gönderim Kayıtları",
                "LEFT JOIN + WHERE",
                "Hata veren e-postaları ilgili müşteri ve lisans anahtarıyla birlikte listeler.",
                """
                SELECT ml.mail_log_id AS "Log ID",
                       c.customer_name AS "Müşteri",
                       l.license_key AS "Lisans",
                       ml.recipient_email AS "Alıcı",
                       ml.sent_at AS "Tarih",
                       ml.error_message AS "Hata Mesajı"
                FROM mail_logs ml
                LEFT JOIN licenses l ON l.license_id = ml.license_id
                LEFT JOIN customers c ON c.customer_id = COALESCE(ml.customer_id, l.customer_id)
                WHERE ml.is_success = FALSE
                ORDER BY ml.sent_at DESC;
                """
            ),
            (
                "SQL-09",
                "Müşteri — Uzman — Tedarikçi Matrisi (BCNF Doğrulaması)",
                "6 Tablo JOIN",
                "Her uzmanın tek tedarikçiye bağlı olduğu BCNF yapısını müşterilerle birleştirir.",
                """
                SELECT u.full_name AS "Uzman",
                       r.role_name AS "Yetki Rolü",
                       pr.provider_name AS "Tedarikçi",
                       c.customer_name AS "Sorumlu Müşteri",
                       cs.assigned_at AS "Atama Tarihi"
                FROM customer_specialists cs
                JOIN provider_specialists ps ON ps.user_id = cs.user_id
                JOIN users u ON u.user_id = ps.user_id
                JOIN roles r ON r.role_id = u.role_id
                JOIN providers pr ON pr.provider_id = ps.provider_id
                JOIN customers c ON c.customer_id = cs.customer_id
                ORDER BY pr.provider_name, u.full_name, c.customer_name;
                """
            ),
            (
                "SQL-10",
                "Hiç Lisansı Olmayan Atıl Ürünler",
                "LEFT JOIN + IS NULL",
                "Katalogda kayıtlı olup henüz hiçbir müşteriye lisanslanmamış ürünleri bulur.",
                """
                SELECT pr.provider_name AS "Tedarikçi",
                       p.product_id AS "Ürün ID",
                       p.product_name AS "Ürün Adı",
                       p.category AS "Kategori",
                       p.annual_list_price AS "Yıllık Liste Fiyatı"
                FROM products p
                JOIN providers pr ON pr.provider_id = p.provider_id
                LEFT JOIN licenses l ON l.product_id = p.product_id
                WHERE l.license_id IS NULL
                ORDER BY pr.provider_name, p.product_name;
                """
            )
        };

        public async Task<List<VtysSqlReportItem>> GetAllReportsAsync()
        {
            var results = new List<VtysSqlReportItem>();
            await using var conn = await _factory.CreateOpenConnectionAsync();

            foreach (var spec in ReportSpecs)
            {
                var item = new VtysSqlReportItem
                {
                    Code        = spec.Code,
                    Title       = spec.Title,
                    Category    = spec.Category,
                    Description = spec.Desc,
                    SqlQuery    = spec.Sql.Trim()
                };

                await using var cmd = new NpgsqlCommand(spec.Sql, conn);
                await using var reader = await cmd.ExecuteReaderAsync();

                for (int i = 0; i < reader.FieldCount; i++)
                    item.Columns.Add(reader.GetName(i));

                while (await reader.ReadAsync())
                {
                    var row = new List<string>(reader.FieldCount);
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        if (reader.IsDBNull(i))
                        {
                            row.Add("—");
                        }
                        else
                        {
                            var val = reader.GetValue(i);
                            row.Add(val switch
                            {
                                DateTime dt => dt.TimeOfDay == TimeSpan.Zero
                                    ? dt.ToString("dd.MM.yyyy")
                                    : dt.ToString("dd.MM.yyyy HH:mm"),
                                decimal dec => dec.ToString("N2"),
                                bool b      => b ? "Evet" : "Hayır",
                                _           => val.ToString() ?? ""
                            });
                        }
                    }
                    item.Rows.Add(row);
                }

                results.Add(item);
            }

            return results;
        }
    }
}
