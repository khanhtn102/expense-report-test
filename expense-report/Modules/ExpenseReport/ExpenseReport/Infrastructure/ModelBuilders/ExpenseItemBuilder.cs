using Microsoft.EntityFrameworkCore;
using Models = ExpenseReport.Domain.Models;

namespace ExpenseReport.Infrastructure.ModelBuilders;

internal static class ExpenseItemBuilder
{
    public static void BuildExpenseItem(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Models.ExpenseItem>(entity =>
        {
            entity.ToTable("ExpenseItems");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .ValueGeneratedNever();

            entity.Property(e => e.Amount)
                .HasColumnType("decimal(18,2)")
                .IsRequired();

            entity.Property(e => e.Currency)
                .HasMaxLength(3)
                .IsRequired();

            entity.Property(e => e.Category)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.MerchantName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.TransactionDate)
                .HasColumnType("date")
                .IsRequired();
        });
    }
}
