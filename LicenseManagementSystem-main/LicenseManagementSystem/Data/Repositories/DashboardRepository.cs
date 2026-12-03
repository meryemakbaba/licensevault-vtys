using LicenseManagementSystem.Models;
using LicenseManagementSystem.ViewModels;
using Npgsql;
using NpgsqlTypes;

namespace LicenseManagementSystem.Data.Repositories
{
    public class DashboardRepository : IDashboardRepository
    {
        private readonly IDbConnectionFactory _factory;

        public DashboardRepository(IDbConnectionFactory factory) => _factory = factory;

        public async Task<DashboardViewModel> GetDashboardAsync()
        {
            var today     = DateTime.Today;
            var threshold = today.AddDays(30);
            var vm        = new DashboardViewModel();

            await using var conn = await _factory.CreateOpenConnectionAsync();

            // 1. Özet istatistik kartları
            const string countsSql = """
                SELECT
                    (SELECT COUNT(*) FROM customers WHERE is_active = TRUE),
                    (SELECT COUNT(*) FROM providers),
                    (SELECT COUNT(*) FROM licenses WHERE is_active = TRUE);
                """;
            await using (var cmd = new NpgsqlCommand(countsSql, conn))
            await using (var r = await cmd.ExecuteReaderAsync())
            {
                if (await r.ReadAsync())
                {
                    vm.TotalActiveCustomers = r.GetInt32(0);
                    vm.TotalActiveProviders = r.GetInt32(1);
                    vm.TotalActiveLicenses  = r.GetInt32(2);
                }
            }

            // 2. 30 gün içinde sona erecek lisanslar (JOIN)
            const string expiringSql = """
                SELECT l.license_id, l.customer_id, l.product_id, l.license_key,
                       l.seat_count, l.start_date, l.end_date, l.is_active,
                       c.customer_name, p.product_name, pr.provider_id, pr.provider_name
                FROM licenses l
                JOIN customers c  ON c.customer_id  = l.customer_id
                JOIN products p   ON p.product_id   = l.product_id
                JOIN providers pr ON pr.provider_id = p.provider_id
                WHERE l.is_active = TRUE
                  AND l.end_date >= @today
                  AND l.end_date <= @threshold
                ORDER BY l.end_date ASC;
                """;
            await using (var cmd = new NpgsqlCommand(expiringSql, conn))
            {
                cmd.Parameters.Add(new NpgsqlParameter("today", NpgsqlDbType.Date) { Value = today });
                cmd.Parameters.Add(new NpgsqlParameter("threshold", NpgsqlDbType.Date) { Value = threshold });
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    var prov = new Provider { ProviderId = r.GetInt32(10), ProviderName = r.GetString(11) };
                    vm.ExpiringLicenses.Add(new License
                    {
                        LicenseId  = r.GetInt32(0),
                        CustomerId = r.GetInt32(1),
                        ProductId  = r.GetInt32(2),
                        LicenseKey = r.IsDBNull(3) ? null : r.GetString(3),
                        SeatCount  = r.GetInt32(4),
                        StartDate  = r.GetDateTime(5),
                        EndDate    = r.GetDateTime(6),
                        IsActive   = r.GetBoolean(7),
                        ProviderId = prov.ProviderId,
                        Customer   = new Customer { CustomerId = r.GetInt32(1), CustomerName = r.GetString(8) },
                        Product    = new Product { ProductId = r.GetInt32(2), Name = r.GetString(9), ProviderId = prov.ProviderId, Provider = prov },
                        Provider   = prov
                    });
                }
            }
            vm.ExpiringLicensesCount = vm.ExpiringLicenses.Count;

            // 3. Doughnut Chart: Tedarikçi bazında aktif lisans dağılımı (GROUP BY)
            const string providerDistSql = """
                SELECT pr.provider_name, COUNT(l.license_id) AS cnt
                FROM licenses l
                JOIN products p   ON p.product_id   = l.product_id
                JOIN providers pr ON pr.provider_id = p.provider_id
                WHERE l.is_active = TRUE
                GROUP BY pr.provider_id, pr.provider_name
                ORDER BY cnt DESC, pr.provider_name ASC;
                """;
            await using (var cmd = new NpgsqlCommand(providerDistSql, conn))
            await using (var r = await cmd.ExecuteReaderAsync())
            {
                while (await r.ReadAsync())
                {
                    vm.ProviderChartLabels.Add(r.GetString(0));
                    vm.ProviderChartData.Add(r.GetInt32(1));
                }
            }

            // 4. Bar Chart: Geçmiş 2 ay + bu ay + gelecek 3 ay (DATE_TRUNC + GROUP BY)
            var windowStart = new DateTime(today.Year, today.Month, 1).AddMonths(-2);
            var windowEnd   = new DateTime(today.Year, today.Month, 1).AddMonths(4).AddDays(-1);
            const string monthlySql = """
                SELECT EXTRACT(YEAR FROM end_date)::INT AS yr,
                       EXTRACT(MONTH FROM end_date)::INT AS mn,
                       COUNT(*)::INT AS cnt
                FROM licenses
                WHERE end_date >= @winStart AND end_date <= @winEnd
                GROUP BY yr, mn
                ORDER BY yr, mn;
                """;

            var monthCounts = new Dictionary<(int Year, int Month), int>();
            await using (var cmd = new NpgsqlCommand(monthlySql, conn))
            {
                cmd.Parameters.Add(new NpgsqlParameter("winStart", NpgsqlDbType.Date) { Value = windowStart });
                cmd.Parameters.Add(new NpgsqlParameter("winEnd", NpgsqlDbType.Date) { Value = windowEnd });
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    monthCounts[(r.GetInt32(0), r.GetInt32(1))] = r.GetInt32(2);
            }

            for (int i = -2; i < 4; i++)
            {
                var d = new DateTime(today.Year, today.Month, 1).AddMonths(i);
                vm.ExpiryChartLabels.Add(d.ToString("MMM yyyy"));
                vm.ExpiryChartData.Add(monthCounts.TryGetValue((d.Year, d.Month), out var c) ? c : 0);
            }

            return vm;
        }
    }
}
