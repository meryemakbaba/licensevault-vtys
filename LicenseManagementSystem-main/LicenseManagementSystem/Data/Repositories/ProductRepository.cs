using LicenseManagementSystem.Models;
using Npgsql;

namespace LicenseManagementSystem.Data.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly IDbConnectionFactory _factory;

        public ProductRepository(IDbConnectionFactory factory) => _factory = factory;

        public async Task<List<Product>> GetAllWithProviderAsync()
        {
            const string sql = """
                SELECT p.product_id, p.provider_id, p.product_name, p.category,
                       p.annual_list_price, p.description, pr.provider_name
                FROM products p
                JOIN providers pr ON pr.provider_id = p.provider_id
                ORDER BY pr.provider_name, p.product_name;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            var list = new List<Product>();
            while (await reader.ReadAsync())
            {
                var prov = new Provider
                {
                    ProviderId   = reader.GetInt32(1),
                    ProviderName = reader.GetString(6)
                };
                list.Add(new Product
                {
                    ProductId       = reader.GetInt32(0),
                    ProviderId      = reader.GetInt32(1),
                    Name            = reader.GetString(2),
                    Category        = reader.GetString(3),
                    AnnualListPrice = reader.GetDecimal(4),
                    Description     = reader.IsDBNull(5) ? null : reader.GetString(5),
                    Provider        = prov
                });
            }
            return list;
        }

        public async Task<Product?> GetByIdAsync(int id)
        {
            const string sql = """
                SELECT product_id, provider_id, product_name, category, annual_list_price, description
                FROM products
                WHERE product_id = @id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync()) return null;
            return new Product
            {
                ProductId       = reader.GetInt32(0),
                ProviderId      = reader.GetInt32(1),
                Name            = reader.GetString(2),
                Category        = reader.GetString(3),
                AnnualListPrice = reader.GetDecimal(4),
                Description     = reader.IsDBNull(5) ? null : reader.GetString(5)
            };
        }

        public async Task<List<Product>> GetByProviderAsync(int providerId)
        {
            const string sql = """
                SELECT product_id, provider_id, product_name, category, annual_list_price, description
                FROM products
                WHERE provider_id = @providerId
                ORDER BY product_name;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("providerId", providerId);
            await using var reader = await cmd.ExecuteReaderAsync();

            var list = new List<Product>();
            while (await reader.ReadAsync())
            {
                list.Add(new Product
                {
                    ProductId       = reader.GetInt32(0),
                    ProviderId      = reader.GetInt32(1),
                    Name            = reader.GetString(2),
                    Category        = reader.GetString(3),
                    AnnualListPrice = reader.GetDecimal(4),
                    Description     = reader.IsDBNull(5) ? null : reader.GetString(5)
                });
            }
            return list;
        }

        public async Task<int> CreateAsync(Product product)
        {
            const string sql = """
                INSERT INTO products (provider_id, product_name, category, annual_list_price, description)
                VALUES (@providerId, @name, @category, @price, @desc)
                RETURNING product_id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("providerId", product.ProviderId);
            cmd.Parameters.AddWithValue("name", product.Name);
            cmd.Parameters.AddWithValue("category", string.IsNullOrWhiteSpace(product.Category) ? "Software" : product.Category.Trim());
            cmd.Parameters.AddWithValue("price", product.AnnualListPrice);
            cmd.Parameters.AddWithValue("desc", string.IsNullOrWhiteSpace(product.Description) ? DBNull.Value : product.Description.Trim());

            var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            product.ProductId = id;
            return id;
        }

        public async Task<bool> UpdateAsync(Product product)
        {
            const string sql = """
                UPDATE products
                SET provider_id       = @providerId,
                    product_name      = @name,
                    category          = @category,
                    annual_list_price = @price,
                    description       = @desc
                WHERE product_id = @id;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", product.ProductId);
            cmd.Parameters.AddWithValue("providerId", product.ProviderId);
            cmd.Parameters.AddWithValue("name", product.Name);
            cmd.Parameters.AddWithValue("category", string.IsNullOrWhiteSpace(product.Category) ? "Software" : product.Category.Trim());
            cmd.Parameters.AddWithValue("price", product.AnnualListPrice);
            cmd.Parameters.AddWithValue("desc", string.IsNullOrWhiteSpace(product.Description) ? DBNull.Value : product.Description.Trim());

            return await cmd.ExecuteNonQueryAsync() > 0;
        }
    }
}
