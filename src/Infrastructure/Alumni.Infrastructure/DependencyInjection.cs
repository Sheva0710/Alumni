using Alumni.Application.Interfaces;
using Alumni.Infrastructure.Options;
using Alumni.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Alumni.Infrastructure
{
    /// <summary>
    /// Alumni.Infrastructure (Out Services) DI kayıt uzantıları.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.Configure<MailtrapOptions>(configuration.GetSection(MailtrapOptions.SectionName));
            services.Configure<GeminiOptions>(configuration.GetSection(GeminiOptions.SectionName));

            services.AddHttpClient<IEmailService, MailtrapEmailService>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(15);
            });

            services.AddHttpClient<IAiAssistantService, GeminiAssistantService>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            });

            return services;
        }
    }
}
