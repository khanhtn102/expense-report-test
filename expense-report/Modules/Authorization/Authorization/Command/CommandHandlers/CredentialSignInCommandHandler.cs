using Authorization.Command.Commands;
using Authorization.Domain.Dtos;
using Authorization.Domain.Repositories;
using Authorization.Infrastructure;
using Authorization.Query.Queries;
using Expense.Shared.Consts.Caching;
using Expense.Shared.CQRS;
using Expense.Shared.Data;
using Expense.Shared.Exceptions;
using Expense.Shared.Options;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Authorization.Command.CommandHandlers
{
    internal class CredentialSignInCommandHandler(
        ApplicationAggregateArgument<AuthorizationContext> aggregateArgument,
        IJwtTokenService _jwtTokenService,
        IMemoryCache _memoryCache,
        IOptions<SessionOption> _sessionOption,
        IOptions<JwtOption> _jwtOption,
        ISender _sender)
        : ICommandHandler<CredentialSignInCommand, AuthenticationDto>
    {
        public async Task<AuthenticationDto> Handle(CredentialSignInCommand request, CancellationToken cancellationToken)
        {
            var user = await aggregateArgument.Context.Users
                .Include(u => u.Credential)
                .FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken)
                .ConfigureAwait(false);

            if (user?.Credential is null)
            {
                throw new BusinessException("Invalid credentials.");
            }

            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.Credential.PasswordHash))
            {
                throw new BusinessException("Invalid credentials.");
            }

            var accessToken = _jwtTokenService.GenerateAccessToken(user);
            var idToken = _jwtTokenService.GenerateIdToken(user);
            var sessionId = Guid.NewGuid().ToString();

            var slidingExpiration = TimeSpan.FromMinutes(_sessionOption.Value.TimeoutMinutes);
            var cacheOptions = new MemoryCacheEntryOptions { SlidingExpiration = slidingExpiration };

            _memoryCache.Set($"{CacheKey.SessionPrefix}{sessionId}", sessionId, cacheOptions);

            var scopes = await _sender.Send(new GetUserScopesQuery(user.Email), cancellationToken).ConfigureAwait(false);
            _memoryCache.Set($"{CacheKey.ScopesPrefix}{user.Email}", scopes, cacheOptions);

            return new AuthenticationDto
            {
                AccessToken = accessToken,
                IdToken = idToken,
                SessionId = sessionId,
                ExpiresIn = _jwtOption.Value.ExpirationMinutes * 60,
                TokenType = "Bearer",
            };
        }
    }
}
