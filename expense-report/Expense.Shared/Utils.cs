using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace Expense.Shared
{
    public static class Utils
    {
        private static SequentialGuidValueGenerator _generator = new SequentialGuidValueGenerator();

        public static Guid GetNewGuid(EntityEntry entityEntry = null)
        {
            return _generator.Next(entityEntry);
        }

        public static bool IsImplementedInterface(object obj, Type interfaceType)
        {
            if (obj is null)
            {
                return false;
            }

            var interfaces = obj.GetType().GetInterfaces();
            return interfaces.Any(i => i == interfaceType);
        }
    }
}
