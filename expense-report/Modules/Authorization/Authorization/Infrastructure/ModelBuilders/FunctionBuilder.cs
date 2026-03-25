using Authorization.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Authorization.Infrastructure.ModelBuilders
{
    public static class FunctionBuilder
    {
        public static void BuildFunction(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Function>(entity =>
            {
                entity.ToTable("Function");

                entity.HasKey(e => e.Scope);
            });
        }
    }
}
