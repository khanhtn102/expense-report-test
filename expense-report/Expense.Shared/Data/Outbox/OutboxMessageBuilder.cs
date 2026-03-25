using Microsoft.EntityFrameworkCore;

namespace Expense.Shared.Data.Outbox
{
    public static class OutboxMessageBuilder
    {
        public static void BuildOutboxMessage(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OutboxMessage>(entity =>
            {
                entity.ToTable("OutboxMessage");

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).ValueGeneratedNever();

                entity.Property(e => e.Type)
                    .HasMaxLength(1000)
                    .IsRequired();
            });
        }
    }
}
