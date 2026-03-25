using Expense.Shared.Domain.Constracts;

namespace Expense.Shared.Data.Repositories
{
    public interface IRepository : IRepository<IAggregate>
    {
    }

    public interface IRepository<TEntity> where TEntity : IAggregate
    {
    }
}
