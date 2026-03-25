using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ExpenseReport.Infrastructure;

internal sealed class ExpenseReportContextFactory : IDesignTimeDbContextFactory<ExpenseReportContext>
{
    public ExpenseReportContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ExpenseReportContext>();

        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\mssqllocaldb;Database=expense-report;Trusted_Connection=True;",
            o => o.MigrationsHistoryTable(
                tableName: HistoryRepository.DefaultTableName,
                schema: SchemaName.Default));

        return new ExpenseReportContext(optionsBuilder.Options);
    }
}
