using System.IdentityModel.Tokens.Jwt;
using Authorization.Command.Commands;
using Authorization.Domain.Dtos;
using Authorization.Domain.Repositories;
using Authorization.Query.Queries;
using AutoMapper;
using Expense.Shared.Consts.Caching;
using Expense.Shared.CQRS;
using Expense.Shared.Options;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Authorization.Command.CommandHandlers
{
    internal class SingInCommandHandler(
        IMapper _mapper,
        IAuthenticationRepository _authenticationRepository,
        IMemoryCache _memoryCache,
        IOptions<SessionOption> _sessionOption,
        ISender _sender)
        : ICommandHandler<SignInCommand, AuthenticationDto>
    {
        public async Task<AuthenticationDto> Handle(SignInCommand request, CancellationToken cancellationToken)
        {
            var tokenData = await _authenticationRepository.ExchangeTokenAsync(request.Code).ConfigureAwait(false);
            if (tokenData is null)
            {
                return null;
            }

            var authentication = _mapper.Map<AuthenticationDto>(tokenData);

            var sessionId = Guid.NewGuid().ToString();
            authentication.SessionId = sessionId;

            var slidingExpiration = TimeSpan.FromMinutes(_sessionOption.Value.TimeoutMinutes);
            var cacheOptions = new MemoryCacheEntryOptions { SlidingExpiration = slidingExpiration };

            // Store session ID (value is just a marker, we only care about existence)
            _memoryCache.Set($"{CacheKey.SessionPrefix}{sessionId}", sessionId, cacheOptions);

            // Pre-populate scope cache so the first authorized request needs no DB round-trip
            var email = ExtractEmail(tokenData.IdToken);
            if (!string.IsNullOrEmpty(email))
            {
                var scopes = await _sender.Send(new GetUserScopesQuery(email), cancellationToken).ConfigureAwait(false);
                _memoryCache.Set($"{CacheKey.ScopesPrefix}{email}", scopes, cacheOptions);
            }

            return authentication;
        }

        private static string? ExtractEmail(string? idToken)
        {
            if (string.IsNullOrEmpty(idToken))
            {
                return null;
            }

            var handler = new JwtSecurityTokenHandler();
            if (!handler.CanReadToken(idToken))
            {
                return null;
            }

            var jwt = handler.ReadJwtToken(idToken);
            return jwt.Claims.FirstOrDefault(c => c.Type == "email")?.Value;
        }
    }
}
