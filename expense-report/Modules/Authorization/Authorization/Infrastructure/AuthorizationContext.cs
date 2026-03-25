using Authorization.Domain.Models;
using Authorization.Infrastructure.ModelBuilders;
using Expense.Shared.Data.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Authorization.Infrastructure
{
    public static class SchemaName
    {
        public const string Default = "authorization";
    }

    internal class AuthorizationContext : DbContext
    {
        public AuthorizationContext(DbContextOptions<AuthorizationContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }

        public DbSet<Role> Roles { get; set; }

        public DbSet<Function> Functions { get; set; }

        public DbSet<UserCredential> UserCredentials { get; set; }

        public DbSet<OutboxMessage> OutboxMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Set default schema
            modelBuilder.HasDefaultSchema(SchemaName.Default);

            modelBuilder.BuildUser();
            modelBuilder.BuildUserCredential();
            modelBuilder.BuildRole();
            modelBuilder.BuildUserRole();
            modelBuilder.BuildFunction();
            modelBuilder.BuildRoleFunction();
            modelBuilder.BuildOutboxMessage();

            base.OnModelCreating(modelBuilder);
        }
    }
}
