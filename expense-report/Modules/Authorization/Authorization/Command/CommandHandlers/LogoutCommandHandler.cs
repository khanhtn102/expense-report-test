using Authorization.Command.Commands;
using Expense.Shared.Consts.Caching;
using Expense.Shared.CQRS;
using Microsoft.Extensions.Caching.Memory;

namespace Authorization.Command.CommandHandlers
{
    internal class LogoutCommandHandler(IMemoryCache _memoryCache)
        : ICommandHandler<LogoutCommand, bool>
    {
        public Task<bool> Handle(LogoutCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(request.SessionId))
            {
                return Task.FromResult(false);
            }

            // Remove session from cache
            var cacheKey = $"{CacheKey.SessionPrefix}{request.SessionId}";
            _memoryCache.Remove(cacheKey);

            return Task.FromResult(true);
        }
    }
}
