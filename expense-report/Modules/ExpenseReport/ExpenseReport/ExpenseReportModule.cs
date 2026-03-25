using Expense.Shared.Data;
using ExpenseReport.Domain;
using ExpenseReport.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseReport;

public static class ExpenseReportModule
{
    public static IServiceCollection AddExpenseReportModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructures(configuration);

        services.AddAutoMapper(typeof(AutoMapperExpenseReportProfile));

        return services;
    }

    public static IApplicationBuilder UseExpenseReportModule(this IApplicationBuilder app)
    {
        app.UseMigration<ExpenseReportContext>();

        return app;
    }
}
