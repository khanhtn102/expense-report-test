using Authorization.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Authorization.Infrastructure.ModelBuilders
{
    public static class UserCredentialBuilder
    {
        public static void BuildUserCredential(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<UserCredential>(entity =>
            {
                entity.ToTable("UserCredential");

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PasswordHash)
                    .IsRequired();

                entity.HasOne(e => e.User)
                    .WithOne(u => u.Credential)
                    .HasForeignKey<UserCredential>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.UserId)
                    .IsUnique();
            });
        }
    }
}
