using LicenseManagementSystem.Models;
using LicenseManagementSystem.ViewModels;
using Npgsql;
using NpgsqlTypes;

namespace LicenseManagementSystem.Data.Repositories
{
    public class MailLogRepository : IMailLogRepository
    {
        private readonly IDbConnectionFactory _factory;

        public MailLogRepository(IDbConnectionFactory factory) => _factory = factory;

        public async Task<List<MailLogViewModel>> GetAllWithCustomerAsync()
        {
            const string sql = """
                SELECT ml.mail_log_id, ml.customer_id, ml.license_id, ml.notification_type_id,
                       ml.recipient_email, ml.subject, COALESCE(nt.title, '') AS reason, ml.html_body,
                       ml.sent_at, ml.is_success, ml.error_message,
                       COALESCE(c.customer_name, c_email.customer_name) AS customer_name
                FROM mail_logs ml
                LEFT JOIN notification_types nt ON nt.notification_type_id = ml.notification_type_id
                LEFT JOIN licenses l            ON l.license_id = ml.license_id
                LEFT JOIN customers c           ON c.customer_id = COALESCE(ml.customer_id, l.customer_id)
                -- Sahipsiz eski kayıtlar için yedek: alıcı adresi bir müşterinin bildirim adresiyse onu göster
                LEFT JOIN LATERAL (
                    SELECT cx.customer_name
                    FROM customer_notification_emails ne
                    JOIN customers cx ON cx.customer_id = ne.customer_id
                    WHERE ml.customer_id IS NULL AND ml.license_id IS NULL
                      AND LOWER(ne.contact_email) = LOWER(ml.recipient_email)
                    ORDER BY cx.customer_id
                    LIMIT 1
                ) c_email ON TRUE
                ORDER BY ml.sent_at DESC, ml.mail_log_id DESC;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            var list = new List<MailLogViewModel>();
            while (await reader.ReadAsync())
                list.Add(MapMailLogVm(reader));
            return list;
        }

        public async Task<MailLogViewModel?> GetByIdWithCustomerAsync(int id)
        {
            const string sql = """
                SELECT ml.mail_log_id, ml.customer_id, ml.license_id, ml.notification_type_id,
                       ml.recipient_email, ml.subject, COALESCE(nt.title, '') AS reason, ml.html_body,
                       ml.sent_at, ml.is_success, ml.error_message,
                       COALESCE(c.customer_name, c_email.customer_name) AS customer_name
                FROM mail_logs ml
                LEFT JOIN notification_types nt ON nt.notification_type_id = ml.notification_type_id
                LEFT JOIN licenses l            ON l.license_id = ml.license_id
                LEFT JOIN customers c           ON c.customer_id = COALESCE(ml.customer_id, l.customer_id)
                -- Sahipsiz eski kayıtlar için yedek: alıcı adresi bir müşterinin bildirim adresiyse onu göster
                LEFT JOIN LATERAL (
                    SELECT cx.customer_name
                    FROM customer_notification_emails ne
                    JOIN customers cx ON cx.customer_id = ne.customer_id
                    WHERE ml.customer_id IS NULL AND ml.license_id IS NULL
                      AND LOWER(ne.contact_email) = LOWER(ml.recipient_email)
                    ORDER BY cx.customer_id
                    LIMIT 1
                ) c_email ON TRUE
                WHERE ml.mail_log_id = @id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync() ? MapMailLogVm(reader) : null;
        }

        public async Task InsertAsync(MailLog log)
        {
            const string sql = """
                INSERT INTO mail_logs
                    (customer_id, license_id, notification_type_id,
                     recipient_email, subject, html_body,
                     sent_at, is_success, error_message)
                VALUES
                    (-- 3NF: lisansa bağlı maillerde müşteri licenses üzerinden türetilir, ayrıca yazılmaz
                     CASE WHEN CAST(@licenseId AS INT) IS NULL
                          THEN COALESCE(CAST(@customerId AS INT),
                                        (SELECT ne.customer_id FROM customer_notification_emails ne
                                         WHERE LOWER(ne.contact_email) = LOWER(@to)
                                         ORDER BY ne.customer_id LIMIT 1))
                     END,  -- chk_mail_logs_single_owner: license_id doluysa customer_id NULL yazılır
                     CAST(@licenseId AS INT),
                     -- Bildirim türü, uygulamanın gönderdiği sebep metninden notification_types kodu ile eşlenir
                     COALESCE(CAST(@notificationTypeId AS INT),
                              (SELECT notification_type_id FROM notification_types WHERE code =
                                  CASE
                                      WHEN CAST(@reason AS TEXT) LIKE 'Hoş Geldiniz%'        THEN 'WELCOME'
                                      WHEN CAST(@reason AS TEXT) LIKE 'Lisans Atandı%'       THEN 'LICENSE_ASSIGNED'
                                      WHEN CAST(@reason AS TEXT) LIKE 'Uyarı 30 %'           THEN 'WARN_30'
                                      WHEN CAST(@reason AS TEXT) LIKE 'Uyarı 10 %'           THEN 'WARN_10'
                                      WHEN CAST(@reason AS TEXT) LIKE 'Uyarı 1 %'            THEN 'WARN_1'
                                      WHEN CAST(@reason AS TEXT) LIKE 'Lisans Süresi Doldu%' THEN 'EXPIRED'
                                      WHEN CAST(@reason AS TEXT) LIKE 'SMTP Test%'           THEN 'SMTP_TEST'
                                      WHEN CAST(@reason AS TEXT) LIKE 'Trigger Test%'        THEN 'SMTP_TEST'
                                  END)),
                     @to, @subject, @htmlBody,
                     @sentAt, @isSuccess, @errorMessage)
                RETURNING mail_log_id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("customerId", log.CustomerId.HasValue ? log.CustomerId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("licenseId", log.LicenseId.HasValue ? log.LicenseId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("notificationTypeId", log.NotificationTypeId.HasValue ? log.NotificationTypeId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("to", log.To);
            cmd.Parameters.AddWithValue("subject", log.Subject);
            cmd.Parameters.AddWithValue("reason", log.Reason);
            cmd.Parameters.AddWithValue("htmlBody", log.HtmlBody);
            cmd.Parameters.Add(new NpgsqlParameter("sentAt", NpgsqlDbType.Timestamp)
            {
                Value = DateTime.SpecifyKind(log.SentAt, DateTimeKind.Unspecified)
            });
            cmd.Parameters.AddWithValue("isSuccess", log.IsSuccess);
            cmd.Parameters.AddWithValue("errorMessage", string.IsNullOrEmpty(log.ErrorMessage) ? DBNull.Value : log.ErrorMessage);

            log.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        private static MailLogViewModel MapMailLogVm(NpgsqlDataReader r) => new()
        {
            Log = new MailLog
            {
                Id                 = r.GetInt32(0),
                CustomerId         = r.IsDBNull(1) ? null : r.GetInt32(1),
                LicenseId          = r.IsDBNull(2) ? null : r.GetInt32(2),
                NotificationTypeId = r.IsDBNull(3) ? null : r.GetInt32(3),
                To                 = r.GetString(4),
                Subject            = r.GetString(5),
                Reason             = r.GetString(6),
                HtmlBody           = r.GetString(7),
                SentAt             = r.GetDateTime(8),
                IsSuccess          = r.GetBoolean(9),
                ErrorMessage       = r.IsDBNull(10) ? null : r.GetString(10)
            },
            CustomerName = r.IsDBNull(11) ? null : r.GetString(11)
        };
    }
}
