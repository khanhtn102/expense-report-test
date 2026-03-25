using Authorization.Command.Commands;
using Authorization.Domain.Dtos;
using Authorization.Domain.Repositories;
using AutoMapper;
using Expense.Shared.Consts.Caching;
using Expense.Shared.CQRS;
using Expense.Shared.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Authorization.Command.CommandHandlers
{
    public class RefreshTokenCommandHandler(
        IMapper _mapper,
        IAuthenticationRepository _authenticationRepository,
        IMemoryCache _memoryCache,
        IOptions<SessionOption> _sessionOption)
        : ICommandHandler<RefreshTokenCommand, AuthenticationDto>
    {
        public async Task<AuthenticationDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        {
            // Refresh the token with Auth0
            var tokenData = await _authenticationRepository.RefreshTokenAsync(request.RefreshToken).ConfigureAwait(false);
            if (tokenData is null)
            {
                return null;
            }

            var authentication = _mapper.Map<AuthenticationDto>(tokenData);

            // Use the existing session ID from the request
            authentication.SessionId = request.SessionId;

            // Extend the session by re-storing it with sliding expiration
            var cacheKey = $"{CacheKey.SessionPrefix}{request.SessionId}";
            var slidingExpiration = TimeSpan.FromMinutes(_sessionOption.Value.TimeoutMinutes);

            var cacheOptions = new MemoryCacheEntryOptions
            {
                SlidingExpiration = slidingExpiration
            };

            // Re-store session ID to reset the sliding expiration timer
            _memoryCache.Set(cacheKey, request.SessionId, cacheOptions);

            return authentication;
        }
    }
}
