using LicenseManagementSystem.Models;
using Npgsql;

namespace LicenseManagementSystem.Data.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly IDbConnectionFactory _factory;

        public UserRepository(IDbConnectionFactory factory) => _factory = factory;

        public async Task<User?> GetActiveByUsernameAsync(string username)
        {
            const string sql = """
                SELECT u.user_id, u.username, u.full_name, u.email,
                       u.password_hash, u.role_id, r.role_name, u.is_active, u.created_at
                FROM users u
                JOIN roles r ON r.role_id = u.role_id
                WHERE u.username = @username AND u.is_active = TRUE
                LIMIT 1;
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("username", username);
            await using var reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync()) return null;
            return new User
            {
                Id           = reader.GetInt32(0),
                Username     = reader.GetString(1),
                FullName     = reader.GetString(2),
                Email        = reader.GetString(3),
                PasswordHash = reader.GetString(4),
                RoleId       = reader.GetInt32(5),
                RoleName     = reader.GetString(6),
                IsActive     = reader.GetBoolean(7),
                CreatedAt    = reader.GetDateTime(8)
            };
        }

        public async Task EnsureDefaultUserAsync(string username, string passwordHash)
        {
            const string sql = """
                INSERT INTO roles (role_name, description)
                VALUES ('Admin', 'Sistem Yöneticisi')
                ON CONFLICT (role_name) DO NOTHING;

                INSERT INTO users (username, full_name, email, password_hash, role_id, is_active)
                SELECT @username, 'Meryem Akbaba', 'meryem.akbaba@licensevault.com', @hash,
                       (SELECT role_id FROM roles WHERE role_name = 'Admin' LIMIT 1), TRUE
                WHERE NOT EXISTS (SELECT 1 FROM users WHERE username = @username);
                """;

            await using var conn = await _factory.CreateOpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("username", username);
            cmd.Parameters.AddWithValue("hash", passwordHash);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
