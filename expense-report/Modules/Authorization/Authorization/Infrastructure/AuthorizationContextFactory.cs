using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Authorization.Infrastructure;

internal sealed class AuthorizationContextFactory : IDesignTimeDbContextFactory<AuthorizationContext>
{
    public AuthorizationContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AuthorizationContext>();

        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\mssqllocaldb;Database=expense-report;Trusted_Connection=True;",
            o => o.MigrationsHistoryTable(
                tableName: HistoryRepository.DefaultTableName,
                schema: SchemaName.Default));

        return new AuthorizationContext(optionsBuilder.Options);
    }
}
