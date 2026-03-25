using Authorization.Domain;
using Authorization.Infrastructure;
using Expense.Shared.Data;
using Expense.Shared.Data.Seed;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Authorization
{
    public static class AuthorizationModule
    {
        public static IServiceCollection AddAuthorizationModule(this IServiceCollection services, IConfiguration configuration)
        {
            // Register services here

            services.AddInfrastructures(configuration);

            services.AddAutoMapper(typeof(AutoMapperDomainModelProfile));

            return services;
        }

        public static IApplicationBuilder UseAuthorizationModule(this IApplicationBuilder app)
        {
            app.UseMigration<AuthorizationContext>();

            using var scope = app.ApplicationServices.CreateScope();
            var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
            seeder.SeedAllAsync().GetAwaiter().GetResult();

            return app;
        }
    }
}
