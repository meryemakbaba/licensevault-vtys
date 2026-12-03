using LicenseManagementSystem.Models;
using Npgsql;

namespace LicenseManagementSystem.Data.Repositories
{
    public class ProviderRepository : IProviderRepository
    {
        private readonly IDbConnectionFactory _factory;

        public ProviderRepository(IDbConnectionFactory factory) => _factory = factory;

        public async Task<List<Provider>> GetAllAsync()
        {
            const string sql = """
                SELECT provider_id, provider_name, support_email, website, description
                FROM providers
                ORDER BY provider_name;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            var list = new List<Provider>();
            while (await reader.ReadAsync())
                list.Add(MapProvider(reader));
            return list;
        }

        public async Task<Provider?> GetByIdAsync(int id)
        {
            const string sql = """
                SELECT provider_id, provider_name, support_email, website, description
                FROM providers
                WHERE provider_id = @id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();

            return await reader.ReadAsync() ? MapProvider(reader) : null;
        }

        public async Task<Provider?> GetByIdWithLicensesAsync(int id)
        {
            var provider = await GetByIdAsync(id);
            if (provider == null) return null;

            const string licSql = """
                SELECT l.license_id, l.customer_id, l.product_id, l.license_key,
                       l.seat_count, l.start_date, l.end_date, l.is_active,
                       c.customer_name, p.product_name
                FROM licenses l
                JOIN products p  ON p.product_id  = l.product_id
                JOIN customers c ON c.customer_id = l.customer_id
                WHERE p.provider_id = @id
                ORDER BY l.end_date;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(licSql, conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();

            var licenses = new List<License>();
            while (await reader.ReadAsync())
            {
                licenses.Add(new License
                {
                    LicenseId  = reader.GetInt32(0),
                    CustomerId = reader.GetInt32(1),
                    ProductId  = reader.GetInt32(2),
                    LicenseKey = reader.IsDBNull(3) ? null : reader.GetString(3),
                    SeatCount  = reader.GetInt32(4),
                    StartDate  = reader.GetDateTime(5),
                    EndDate    = reader.GetDateTime(6),
                    IsActive   = reader.GetBoolean(7),
                    ProviderId = provider.ProviderId,
                    Provider   = provider,
                    Customer   = new Customer
                    {
                        CustomerId   = reader.GetInt32(1),
                        CustomerName = reader.GetString(8)
                    },
                    Product    = new Product
                    {
                        ProductId  = reader.GetInt32(2),
                        Name       = reader.GetString(9),
                        ProviderId = provider.ProviderId,
                        Provider   = provider
                    }
                });
            }

            provider.Licenses = licenses;
            return provider;
        }

        public async Task<int> CreateAsync(Provider provider)
        {
            const string sql = """
                INSERT INTO providers (provider_name, support_email, website, description)
                VALUES (@name, @email, @web, @desc)
                RETURNING provider_id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("name", provider.ProviderName);
            cmd.Parameters.AddWithValue("email", string.IsNullOrWhiteSpace(provider.SupportEmail) ? DBNull.Value : provider.SupportEmail.Trim());
            cmd.Parameters.AddWithValue("web", string.IsNullOrWhiteSpace(provider.Website) ? DBNull.Value : provider.Website.Trim());
            cmd.Parameters.AddWithValue("desc", string.IsNullOrWhiteSpace(provider.Description) ? DBNull.Value : provider.Description.Trim());

            var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            provider.ProviderId = id;
            return id;
        }

        public async Task<bool> UpdateAsync(Provider provider)
        {
            const string sql = """
                UPDATE providers
                SET provider_name = @name,
                    support_email = @email,
                    website       = @web,
                    description   = @desc
                WHERE provider_id = @id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", provider.ProviderId);
            cmd.Parameters.AddWithValue("name", provider.ProviderName);
            cmd.Parameters.AddWithValue("email", string.IsNullOrWhiteSpace(provider.SupportEmail) ? DBNull.Value : provider.SupportEmail.Trim());
            cmd.Parameters.AddWithValue("web", string.IsNullOrWhiteSpace(provider.Website) ? DBNull.Value : provider.Website.Trim());
            cmd.Parameters.AddWithValue("desc", string.IsNullOrWhiteSpace(provider.Description) ? DBNull.Value : provider.Description.Trim());

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> HasActiveLicensesAsync(int providerId)
        {
            const string sql = """
                SELECT EXISTS(
                    SELECT 1 FROM licenses l
                    JOIN products p ON p.product_id = l.product_id
                    WHERE p.provider_id = @id AND l.is_active = TRUE
                );
                """;
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", providerId);
            return Convert.ToBoolean(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> HasProductsAsync(int providerId)
        {
            const string sql = "SELECT EXISTS(SELECT 1 FROM products WHERE provider_id = @id);";
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", providerId);
            return Convert.ToBoolean(await cmd.ExecuteScalarAsync());
        }

        public async Task<bool> DeleteAsync(int id)
        {
            const string sql = "DELETE FROM providers WHERE provider_id = @id;";
            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        private static Provider MapProvider(NpgsqlDataReader r) => new()
        {
            ProviderId   = r.GetInt32(0),
            ProviderName = r.GetString(1),
            SupportEmail = r.IsDBNull(2) ? null : r.GetString(2),
            Website      = r.IsDBNull(3) ? null : r.GetString(3),
            Description  = r.IsDBNull(4) ? null : r.GetString(4)
        };
    }
}
