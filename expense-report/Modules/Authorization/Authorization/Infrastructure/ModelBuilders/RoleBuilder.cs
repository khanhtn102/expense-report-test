using Authorization.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Authorization.Infrastructure.ModelBuilders
{
    public static class RoleBuilder
    {
        public static void BuildRole(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Role>(entity =>
            {
                entity.ToTable("Role");

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Name)
                    .HasMaxLength(50)
                    .IsRequired();
            });
        }
    }
}
