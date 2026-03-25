using Authorization.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Authorization.Infrastructure.ModelBuilders
{
    public static class RoleFunctionBuilder
    {
        public static void BuildRoleFunction(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<RoleFunction>(entity =>
            {
                entity.ToTable("RoleFunction");

                entity.HasKey(e => new { e.RoleId, e.Scope });

                entity.HasOne(e => e.Role)
                    .WithMany(e => e.RoleFunctions)
                    .HasForeignKey(e => e.RoleId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Function)
                    .WithMany(e => e.RoleFunctions)
                    .HasForeignKey(e => e.Scope)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
