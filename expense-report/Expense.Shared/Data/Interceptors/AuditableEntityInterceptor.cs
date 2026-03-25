using Expense.Shared.Domain.Constracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Expense.Shared.Data.Interceptors
{
    public class AuditableEntityInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            AuditEntities(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private static void AuditEntities(DbContext? context)
        {
            if (context is null)
            {
                return;
            }

            foreach (var entry in context.ChangeTracker.Entries())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        {
                            if (Utils.IsImplementedInterface(entry.Entity, typeof(IBaseEntity)))
                            {
                                ((IBaseEntity)entry.Entity).CreatedAt = DateTime.UtcNow;
                            }

                            break;
                        }
                    case EntityState.Modified:
                        {
                            if (Utils.IsImplementedInterface(entry.Entity, typeof(IBaseEntity)))
                            {
                                entry.Property("CreatedAt").IsModified = false;
                            }

                            if (Utils.IsImplementedInterface(entry.Entity, typeof(IAuditEntity)))
                            {
                                ((IAuditEntity)entry.Entity).UpdatedAt = DateTime.UtcNow;
                            }

                            break;
                        }
                }
            }
        }
    }
}
