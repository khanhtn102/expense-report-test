using MediatR;

namespace Expense.Shared.CQRS;

public interface IQuery<out T> : IRequest<T> where T : notnull
{
}
