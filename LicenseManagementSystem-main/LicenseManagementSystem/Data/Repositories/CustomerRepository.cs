using LicenseManagementSystem.Models;
using Npgsql;
using NpgsqlTypes;

namespace LicenseManagementSystem.Data.Repositories
{
    public class CustomerRepository : ICustomerRepository
    {
        private readonly IDbConnectionFactory _factory;

        public CustomerRepository(IDbConnectionFactory factory) => _factory = factory;

        public async Task<List<Customer>> GetAllAsync()
        {
            const string sql = """
                SELECT c.customer_id, c.customer_name, c.tax_number, ne.contact_email, c.is_active, c.created_at
                FROM customers c
                LEFT JOIN customer_notification_emails ne ON ne.customer_id = c.customer_id
                ORDER BY c.customer_name;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            var list = new List<Customer>();
            while (await reader.ReadAsync())
                list.Add(MapCustomer(reader));
            return list;
        }

        public async Task<List<Customer>> GetActiveForDropdownAsync()
        {
            const string sql = """
                SELECT c.customer_id, c.customer_name, c.tax_number, ne.contact_email, c.is_active, c.created_at
                FROM customers c
                LEFT JOIN customer_notification_emails ne ON ne.customer_id = c.customer_id
                WHERE c.is_active = TRUE
                ORDER BY c.customer_name;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            var list = new List<Customer>();
            while (await reader.ReadAsync())
                list.Add(MapCustomer(reader));
            return list;
        }

        public async Task<Customer?> GetByIdAsync(int id)
        {
            const string sql = """
                SELECT c.customer_id, c.customer_name, c.tax_number, ne.contact_email, c.is_active, c.created_at
                FROM customers c
                LEFT JOIN customer_notification_emails ne ON ne.customer_id = c.customer_id
                WHERE c.customer_id = @id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync() ? MapCustomer(reader) : null;
        }

        public async Task<Customer?> GetByIdWithLicensesAsync(int id)
        {
            var customer = await GetByIdAsync(id);
            if (customer == null) return null;

            const string licSql = """
                SELECT l.license_id, l.customer_id, l.product_id, l.created_by_user_id,
                       l.license_key, l.seat_count, l.start_date, l.end_date,
                       l.is_active,
                       EXISTS (SELECT 1 FROM mail_logs m
                               JOIN notification_types nt USING (notification_type_id)
                               WHERE m.license_id = l.license_id AND nt.code = 'EXPIRED') AS is_expired_notification_sent,
                       p.product_name, pr.provider_id, pr.provider_name
                FROM licenses l
                JOIN products p  ON p.product_id  = l.product_id
                JOIN providers pr ON pr.provider_id = p.provider_id
                WHERE l.customer_id = @id
                ORDER BY l.end_date;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(licSql, conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();

            var licenses = new List<License>();
            while (await reader.ReadAsync())
            {
                var prov = new Provider
                {
                    ProviderId   = reader.GetInt32(11),
                    ProviderName = reader.GetString(12)
                };
                var prod = new Product
                {
                    ProductId  = reader.GetInt32(2),
                    Name       = reader.GetString(10),
                    ProviderId = prov.ProviderId,
                    Provider   = prov
                };
                licenses.Add(new License
                {
                    LicenseId                 = reader.GetInt32(0),
                    CustomerId                = reader.GetInt32(1),
                    ProductId                 = reader.GetInt32(2),
                    CreatedByUserId           = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    LicenseKey                = reader.IsDBNull(4) ? null : reader.GetString(4),
                    SeatCount                 = reader.GetInt32(5),
                    StartDate                 = reader.GetDateTime(6),
                    EndDate                   = reader.GetDateTime(7),
                    IsActive                  = reader.GetBoolean(8),
                    IsExpiredNotificationSent = reader.GetBoolean(9),
                    ProviderId                = prov.ProviderId,
                    Provider                  = prov,
                    Product                   = prod,
                    Customer                  = customer
                });
            }

            customer.Licenses = licenses;
            return customer;
        }

        public async Task<int> CreateAsync(Customer customer)
        {
            // customers + birincil kişi ("Genel İletişim") + birincil EMAIL kanalı tek transaction içinde yazılır.
            const string sql = """
                INSERT INTO customers (customer_name, tax_number, is_active, created_at)
                VALUES (@name, @tax, @active, @createdAt)
                RETURNING customer_id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            int id;
            await using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("name", customer.CustomerName);
                cmd.Parameters.AddWithValue("tax", string.IsNullOrWhiteSpace(customer.TaxNumber) ? DBNull.Value : customer.TaxNumber.Trim());
                cmd.Parameters.AddWithValue("active", customer.IsActive);
                cmd.Parameters.Add(new NpgsqlParameter("createdAt", NpgsqlDbType.Timestamp)
                {
                    Value = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified)
                });
                id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await UpsertNotificationEmailAsync(conn, tx, id, customer.ContactEmail);
            await tx.CommitAsync();

            customer.CustomerId = id;
            return id;
        }

        public async Task<bool> UpdateAsync(Customer customer)
        {
            const string sql = """
                UPDATE customers
                SET customer_name = @name,
                    -- Formlarda vergi no alanı yok; boş gelirse mevcut değer korunur (veri kaybını önler)
                    tax_number    = COALESCE(@tax, tax_number),
                    is_active     = @active
                WHERE customer_id = @id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            await using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("id", customer.CustomerId);
                cmd.Parameters.AddWithValue("name", customer.CustomerName);
                cmd.Parameters.AddWithValue("tax", string.IsNullOrWhiteSpace(customer.TaxNumber) ? DBNull.Value : customer.TaxNumber.Trim());
                cmd.Parameters.AddWithValue("active", customer.IsActive);
                if (await cmd.ExecuteNonQueryAsync() == 0)
                {
                    await tx.RollbackAsync();
                    return false;
                }
            }

            await UpsertNotificationEmailAsync(conn, tx, customer.CustomerId, customer.ContactEmail);
            await tx.CommitAsync();
            return true;
        }

        /// <summary>
        /// Müşterinin bildirim adresini (customer_notification_emails görünümünün kaynağı) yazar:
        /// birincil kişi yoksa "Genel İletişim" adıyla oluşturulur; o kişinin birincil EMAIL kanalı
        /// güncellenir, yoksa eklenir. Yeni adres kişinin mevcut bir kanalıysa o kanal birincil yapılır.
        /// </summary>
        private static async Task UpsertNotificationEmailAsync(NpgsqlConnection conn, NpgsqlTransaction tx,
                                                               int customerId, string email)
        {
            email = (email ?? "").Trim();

            // 1) Birincil kişi (yoksa "Genel İletişim" oluşturulur / birincil yapılır)
            int contactId;
            await using (var cmd = new NpgsqlCommand(
                "SELECT contact_id FROM customer_contacts WHERE customer_id = @cid AND is_primary = TRUE;", conn, tx))
            {
                cmd.Parameters.AddWithValue("cid", customerId);
                var res = await cmd.ExecuteScalarAsync();
                if (res != null && res != DBNull.Value)
                {
                    contactId = Convert.ToInt32(res);
                }
                else
                {
                    await using var ins = new NpgsqlCommand("""
                        INSERT INTO customer_contacts (customer_id, contact_name, is_primary)
                        VALUES (@cid, 'Genel İletişim', TRUE)
                        ON CONFLICT (customer_id, contact_name) DO UPDATE SET is_primary = TRUE
                        RETURNING contact_id;
                        """, conn, tx);
                    ins.Parameters.AddWithValue("cid", customerId);
                    contactId = Convert.ToInt32(await ins.ExecuteScalarAsync());
                }
            }

            // 2) Kişinin mevcut birincil EMAIL kanalı ve yeni adresle eşleşen kanal
            int? primaryId = null, matchId = null;
            await using (var cmd = new NpgsqlCommand("""
                SELECT channel_id, is_primary, LOWER(channel_value) = LOWER(@email) AS is_match
                FROM contact_channels
                WHERE contact_id = @contactId AND channel_type = 'EMAIL'
                  AND (is_primary = TRUE OR LOWER(channel_value) = LOWER(@email));
                """, conn, tx))
            {
                cmd.Parameters.AddWithValue("contactId", contactId);
                cmd.Parameters.AddWithValue("email", email);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    if (r.GetBoolean(1)) primaryId = r.GetInt32(0);
                    if (r.GetBoolean(2)) matchId   = r.GetInt32(0);
                }
            }

            if (primaryId.HasValue && matchId == primaryId)
            {
                // Aynı adres (büyük/küçük harf farkı olabilir) → değeri olduğu gibi yaz
                await ExecAsync(conn, tx, "UPDATE contact_channels SET channel_value = @email WHERE channel_id = @id;",
                    ("email", email), ("id", primaryId.Value));
            }
            else if (matchId.HasValue)
            {
                // Adres kişinin ikincil kanalı olarak zaten var → onu birincil yap
                if (primaryId.HasValue)
                    await ExecAsync(conn, tx, "UPDATE contact_channels SET is_primary = FALSE WHERE channel_id = @id;",
                        ("id", primaryId.Value));
                await ExecAsync(conn, tx, "UPDATE contact_channels SET is_primary = TRUE WHERE channel_id = @id;",
                    ("id", matchId.Value));
            }
            else if (primaryId.HasValue)
            {
                await ExecAsync(conn, tx, "UPDATE contact_channels SET channel_value = @email WHERE channel_id = @id;",
                    ("email", email), ("id", primaryId.Value));
            }
            else
            {
                await ExecAsync(conn, tx, """
                    INSERT INTO contact_channels (contact_id, channel_type, channel_value, is_primary)
                    VALUES (@contactId, 'EMAIL', @email, TRUE);
                    """, ("contactId", contactId), ("email", email));
            }
        }

        private static async Task ExecAsync(NpgsqlConnection conn, NpgsqlTransaction tx, string sql,
                                            params (string Name, object Value)[] parameters)
        {
            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            foreach (var (name, value) in parameters)
                cmd.Parameters.AddWithValue(name, value);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> HasActiveLicensesAsync(int customerId)
        {
            const string sql = "SELECT EXISTS(SELECT 1 FROM licenses WHERE customer_id = @id AND is_active = TRUE);";
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", customerId);
            return Convert.ToBoolean(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> HasAnyLicensesAsync(int customerId)
        {
            const string sql = "SELECT EXISTS(SELECT 1 FROM licenses WHERE customer_id = @id);";
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", customerId);
            return Convert.ToBoolean(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> DeleteAsync(int id)
        {
            const string sql = "DELETE FROM customers WHERE customer_id = @id;";
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<Dictionary<string, string>> GetEmailToNameMapAsync()
        {
            const string sql = """
                SELECT LOWER(ne.contact_email), c.customer_name
                FROM customer_notification_emails ne
                JOIN customers c ON c.customer_id = ne.customer_id
                ORDER BY c.customer_id;
                """;
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            var map = new Dictionary<string, string>();
            while (await reader.ReadAsync())
            {
                var email = reader.GetString(0);
                var name  = reader.GetString(1);
                map.TryAdd(email, name);
            }
            return map;
        }

        public async Task<string?> FindNameByEmailAsync(string email)
        {
            const string sql = """
                SELECT c.customer_name
                FROM customer_notification_emails ne
                JOIN customers c ON c.customer_id = ne.customer_id
                WHERE LOWER(ne.contact_email) = LOWER(@email)
                ORDER BY c.customer_id
                LIMIT 1;
                """;
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("email", email);
            var res = await cmd.ExecuteScalarAsync();
            return res == null || res == DBNull.Value ? null : res.ToString();
        }

        private static Customer MapCustomer(NpgsqlDataReader r) => new()
        {
            CustomerId   = r.GetInt32(0),
            CustomerName = r.GetString(1),
            TaxNumber    = r.IsDBNull(2) ? null : r.GetString(2),
            ContactEmail = r.IsDBNull(3) ? "" : r.GetString(3),
            IsActive     = r.GetBoolean(4),
            CreatedAt    = r.GetDateTime(5)
        };
    }
}
