using Microsoft.EntityFrameworkCore;
using Models = ExpenseReport.Domain.Models;

namespace ExpenseReport.Infrastructure.ModelBuilders;

internal static class ExpenseReportBuilder
{
    public static void BuildExpenseReport(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Models.ExpenseReport>(entity =>
        {
            entity.ToTable("ExpenseReports");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .ValueGeneratedNever();

            entity.Property(e => e.UserId)
                .IsRequired();

            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Description)
                .HasMaxLength(1000);

            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(e => e.TotalAmount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.HasMany(r => r.Items)
                .WithOne()
                .HasForeignKey(i => i.ReportId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Navigation(r => r.Items)
                .HasField("_items")
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            entity.HasIndex(e => e.UserId);

            entity.HasIndex(e => e.Status);
        });
    }
}
