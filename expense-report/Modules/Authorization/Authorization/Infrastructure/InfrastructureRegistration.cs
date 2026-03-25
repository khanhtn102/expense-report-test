using System.Net.Http.Headers;
using System.Net.Mime;
using Authorization.Domain.Repositories;
using Authorization.Infrastructure.Repositories;
using Authorization.Infrastructure.Services;
using Expense.Shared.Consts;
using Expense.Shared.Data;
using Expense.Shared.Data.Interceptors;
using Expense.Shared.Data.Outbox;
using Expense.Shared.Data.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Authorization.Infrastructure
{
    public static class InfrastructureRegistration
    {
        public static IServiceCollection AddInfrastructures(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDataAccess(configuration);

            services.AddOutboxMessagesProcessor<AuthorizationContext>();

            services.AddRepositories();

            services.AddSeeders();

            services.AddServiceClient(configuration);

            return services;
        }

        private static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();
            services.AddScoped<ISaveChangesInterceptor, OutboxMessagesInterceptor>();

            services.AddDbContext<AuthorizationContext>((sp, options) =>
            {
                options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
                options.UseSqlServer(
                    configuration["Database:ConnectionString"],
                    o => o.MigrationsHistoryTable(
                        tableName: HistoryRepository.DefaultTableName,
                        schema: SchemaName.Default));
            });

            services.AddTransient<ApplicationAggregateArgument<AuthorizationContext>>();

            return services;
        }

        private static IServiceCollection AddRepositories(this IServiceCollection services)
        {
            services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
            services.AddScoped<IJwtTokenService, JwtTokenService>();

            return services;
        }

        private static IServiceCollection AddSeeders(this IServiceCollection services)
        {
            services.AddScoped<IDataSeeder, AuthorizationDataSeeder>();

            return services;
        }

        private static IServiceCollection AddServiceClient(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddHttpClient(HttpClientName.Auth0Client, httpClient =>
            {
                httpClient.AddDefaultRequestHeaders();
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                ClientCertificateOptions = ClientCertificateOption.Manual,
                ServerCertificateCustomValidationCallback = delegate { return true; }
            });

            return services;
        }

        private static void AddDefaultRequestHeaders(this HttpClient httpClient)
        {
            /* Add Accept */
            httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.Json));

            /* Add User Agent */
            httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(AppServiceName.Name, AppServiceName.Version));
        }
    }
}
