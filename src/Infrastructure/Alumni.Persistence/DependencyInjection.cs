using System;
using Alumni.Application.Interfaces;
using Alumni.Persistence.Data;
using Alumni.Persistence.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Alumni.Persistence
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = ResolveConnectionString(configuration);

            services.AddDbContext<AlumniDbContext>(options =>
                options.UseNpgsql(connectionString));

            // Veritabanı destekli CRUD Servisleri
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IAnnouncementService, AnnouncementService>();
            services.AddScoped<IJobPostService, JobPostService>();
            services.AddScoped<IApplicationService, ApplicationService>();

            return services;
        }

        /// <summary>
        /// Öncelikle bulut/Render ortamından gelen DATABASE_URL (postgres:// veya postgresql:// URI)
        /// değişkenini, yoksa ConnectionStrings:DefaultConnection değerini Npgsql formatına çözümler.
        /// </summary>
        public static string ResolveConnectionString(IConfiguration configuration)
        {
            var databaseUrl = configuration["DATABASE_URL"];
            if (!string.IsNullOrWhiteSpace(databaseUrl))
            {
                return ConvertDatabaseUrlIfNeeded(databaseUrl.Trim());
            }

            var defaultConnection = configuration.GetConnectionString("DefaultConnection");
            if (!string.IsNullOrWhiteSpace(defaultConnection))
            {
                return ConvertDatabaseUrlIfNeeded(defaultConnection.Trim());
            }

            return "Host=localhost;Port=5432;Database=alumnidb;Username=postgres;Password=postgres;";
        }

        private static string ConvertDatabaseUrlIfNeeded(string rawConnection)
        {
            if (!rawConnection.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
                !rawConnection.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            {
                return rawConnection;
            }

            var uri = new Uri(rawConnection);
            var userInfoParts = uri.UserInfo.Split(':', 2);
            var username = userInfoParts.Length > 0 ? Uri.UnescapeDataString(userInfoParts[0]) : string.Empty;
            var password = userInfoParts.Length > 1 ? Uri.UnescapeDataString(userInfoParts[1]) : string.Empty;
            var database = uri.AbsolutePath.TrimStart('/');

            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = Uri.UnescapeDataString(database),
                Username = username,
                Password = password,
                SslMode = uri.Host.EndsWith(".render.com", StringComparison.OrdinalIgnoreCase)
                    ? SslMode.Require
                    : SslMode.Prefer
            };

            if (!string.IsNullOrWhiteSpace(uri.Query))
            {
                var queryPairs = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
                foreach (var pair in queryPairs)
                {
                    var kv = pair.Split('=', 2);
                    if (kv.Length == 2 &&
                        kv[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase) &&
                        Enum.TryParse<SslMode>(Uri.UnescapeDataString(kv[1]), ignoreCase: true, out var parsedSslMode))
                    {
                        builder.SslMode = parsedSslMode;
                    }
                }
            }

            return builder.ConnectionString;
        }
    }
}
