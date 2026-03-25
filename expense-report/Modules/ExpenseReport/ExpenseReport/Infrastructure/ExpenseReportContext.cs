using Expense.Shared.Data.Outbox;
using ExpenseReport.Infrastructure.ModelBuilders;
using Microsoft.EntityFrameworkCore;
using Models = ExpenseReport.Domain.Models;

namespace ExpenseReport.Infrastructure;

public static class SchemaName
{
    public const string Default = "expense_report";
}

internal sealed class ExpenseReportContext : DbContext
{
    public ExpenseReportContext(DbContextOptions<ExpenseReportContext> options) : base(options)
    {
    }

    public DbSet<Models.ExpenseReport> ExpenseReports { get; set; }

    public DbSet<Models.ExpenseItem> ExpenseItems { get; set; }

    public DbSet<OutboxMessage> OutboxMessages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName.Default);

        modelBuilder.BuildExpenseReport();
        modelBuilder.BuildExpenseItem();
        modelBuilder.BuildOutboxMessage();

        base.OnModelCreating(modelBuilder);
    }
}
