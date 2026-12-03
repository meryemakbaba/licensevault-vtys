using LicenseManagementSystem.Models;
using Npgsql;
using NpgsqlTypes;

namespace LicenseManagementSystem.Data.Repositories
{
    public class LicenseRepository : ILicenseRepository
    {
        private readonly IDbConnectionFactory _factory;

        public LicenseRepository(IDbConnectionFactory factory) => _factory = factory;

        private const string BaseSelectSql = """
            SELECT l.license_id, l.customer_id, l.product_id, l.created_by_user_id,
                   l.license_key, l.seat_count, l.start_date, l.end_date,
                   l.is_active,
                   -- 3NF: "süre doldu maili gönderildi" bilgisi saklanmaz, mail_logs'tan türetilir
                   EXISTS (SELECT 1 FROM mail_logs m
                           JOIN notification_types nt USING (notification_type_id)
                           WHERE m.license_id = l.license_id AND nt.code = 'EXPIRED') AS is_expired_notification_sent,
                   c.customer_name, ne.contact_email,
                   p.product_name, p.provider_id,
                   pr.provider_name
            FROM licenses l
            JOIN customers c  ON c.customer_id  = l.customer_id
            LEFT JOIN customer_notification_emails ne ON ne.customer_id = l.customer_id
            JOIN products p   ON p.product_id   = l.product_id
            JOIN providers pr ON pr.provider_id = p.provider_id
            """;

        public async Task<List<License>> GetAllWithDetailsAsync()
        {
            var sql = BaseSelectSql + "\nORDER BY l.end_date ASC, l.license_id ASC;";
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            var list = new List<License>();
            while (await reader.ReadAsync())
                list.Add(MapJoinedLicense(reader));
            return list;
        }

        public async Task<License?> GetByIdAsync(int id) => await GetByIdWithDetailsAsync(id);

        public async Task<License?> GetByIdWithDetailsAsync(int id)
        {
            var sql = BaseSelectSql + "\nWHERE l.license_id = @id;";
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync() ? MapJoinedLicense(reader) : null;
        }

        public async Task<List<License>> GetActiveWithDetailsAsync(CancellationToken ct = default)
        {
            var sql = BaseSelectSql + "\nWHERE l.is_active = TRUE\nORDER BY l.end_date ASC;";
            await using var conn = await _factory.CreateOpenConnectionAsync(ct);
            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);

            var list = new List<License>();
            while (await reader.ReadAsync(ct))
                list.Add(MapJoinedLicense(reader));
            return list;
        }

        public async Task<int> CreateAsync(License license)
        {
            // 3NF: licenses tablosunda provider_id sütunu yoktur; sadece product_id yazılır.
            const string sql = """
                INSERT INTO licenses
                    (customer_id, product_id, created_by_user_id, license_key,
                     seat_count, start_date, end_date, is_active)
                VALUES
                    (@customerId, @productId, @createdBy, @licenseKey,
                     @seatCount, @startDate, @endDate, @isActive)
                RETURNING license_id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("customerId", license.CustomerId);
            cmd.Parameters.AddWithValue("productId", license.ProductId ?? throw new InvalidOperationException("ProductId zorunludur."));
            cmd.Parameters.AddWithValue("createdBy", license.CreatedByUserId.HasValue ? license.CreatedByUserId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("licenseKey", string.IsNullOrWhiteSpace(license.LicenseKey) ? DBNull.Value : license.LicenseKey.Trim());
            cmd.Parameters.AddWithValue("seatCount", license.SeatCount <= 0 ? 1 : license.SeatCount);
            cmd.Parameters.Add(new NpgsqlParameter("startDate", NpgsqlDbType.Date) { Value = license.StartDate.Date });
            cmd.Parameters.Add(new NpgsqlParameter("endDate", NpgsqlDbType.Date) { Value = license.EndDate.Date });
            cmd.Parameters.AddWithValue("isActive", license.IsActive);

            var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            license.LicenseId = id;
            return id;
        }

        public async Task<bool> UpdateAsync(License license)
        {
            const string sql = """
                UPDATE licenses
                SET customer_id = @customerId,
                    product_id  = @productId,
                    license_key = @licenseKey,
                    seat_count  = @seatCount,
                    start_date  = @startDate,
                    end_date    = @endDate,
                    is_active   = @isActive
                WHERE license_id = @id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", license.LicenseId);
            cmd.Parameters.AddWithValue("customerId", license.CustomerId);
            cmd.Parameters.AddWithValue("productId", license.ProductId ?? throw new InvalidOperationException("ProductId zorunludur."));
            cmd.Parameters.AddWithValue("licenseKey", string.IsNullOrWhiteSpace(license.LicenseKey) ? DBNull.Value : license.LicenseKey.Trim());
            cmd.Parameters.AddWithValue("seatCount", license.SeatCount <= 0 ? 1 : license.SeatCount);
            cmd.Parameters.Add(new NpgsqlParameter("startDate", NpgsqlDbType.Date) { Value = license.StartDate.Date });
            cmd.Parameters.Add(new NpgsqlParameter("endDate", NpgsqlDbType.Date) { Value = license.EndDate.Date });
            cmd.Parameters.AddWithValue("isActive", license.IsActive);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            const string sql = "DELETE FROM licenses WHERE license_id = @id;";
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        private static License MapJoinedLicense(NpgsqlDataReader r)
        {
            var customer = new Customer
            {
                CustomerId   = r.GetInt32(1),
                CustomerName = r.GetString(10),
                ContactEmail = r.IsDBNull(11) ? "" : r.GetString(11)
            };
            var provider = new Provider
            {
                ProviderId   = r.GetInt32(13),
                ProviderName = r.GetString(14)
            };
            var product = new Product
            {
                ProductId  = r.GetInt32(2),
                Name       = r.GetString(12),
                ProviderId = provider.ProviderId,
                Provider   = provider
            };
            return new License
            {
                LicenseId                 = r.GetInt32(0),
                CustomerId                = customer.CustomerId,
                ProductId                 = product.ProductId,
                CreatedByUserId           = r.IsDBNull(3) ? null : r.GetInt32(3),
                LicenseKey                = r.IsDBNull(4) ? null : r.GetString(4),
                SeatCount                 = r.GetInt32(5),
                StartDate                 = r.GetDateTime(6),
                EndDate                   = r.GetDateTime(7),
                IsActive                  = r.GetBoolean(8),
                IsExpiredNotificationSent = r.GetBoolean(9),
                ProviderId                = provider.ProviderId,
                Customer                  = customer,
                Provider                  = provider,
                Product                   = product
            };
        }
    }
}
