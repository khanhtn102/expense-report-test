using MediatR;

namespace Expense.Shared.CQRS;

/// <summary>
/// Command without a response
/// </summary>
public interface ICommand : ICommand<Unit>
{
}


/// <summary>
/// Command with a response
/// </summary>
/// <typeparam name="TResponse"></typeparam>
public interface ICommand<out TResponse> : IRequest<TResponse>
{
}
