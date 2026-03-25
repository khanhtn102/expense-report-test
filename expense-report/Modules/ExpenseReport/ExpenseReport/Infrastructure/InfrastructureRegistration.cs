using Expense.Shared.Data;
using Expense.Shared.Data.Interceptors;
using Expense.Shared.Data.Outbox;
using ExpenseReport.Domain.Repositories;
using ExpenseReport.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseReport.Infrastructure;

internal static class InfrastructureRegistration
{
    internal static IServiceCollection AddInfrastructures(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataAccess(configuration);

        services.AddOutboxMessagesProcessor<ExpenseReportContext>();

        services.AddRepositories();

        return services;
    }

    private static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();
        services.AddScoped<ISaveChangesInterceptor, OutboxMessagesInterceptor>();

        services.AddDbContext<ExpenseReportContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
            options.UseSqlServer(
                configuration["Database:ConnectionString"],
                o => o.MigrationsHistoryTable(
                    tableName: HistoryRepository.DefaultTableName,
                    schema: SchemaName.Default));
        });

        services.AddTransient<ApplicationAggregateArgument<ExpenseReportContext>>();

        return services;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IExpenseReportRepository, ExpenseReportRepository>();

        return services;
    }
}
