using Authorization.Domain.Dtos;
using Authorization.Query.Queries;
using Expense.Shared.CQRS;
using Expense.Shared.Options;
using Microsoft.Extensions.Options;

namespace Authorization.Query.QueryHandlers
{
    public class GetIdentityConfigurationQueryHandler :
        IQueryHandler<GetIdentityConfigurationQuery, IdentityDto>
    {
        private readonly IdentityOption _identityOptions;

        public GetIdentityConfigurationQueryHandler(IOptions<IdentityOption> options)
        {
            _identityOptions = options.Value;
        }

        public async Task<IdentityDto> Handle(GetIdentityConfigurationQuery request, CancellationToken cancellationToken)
        {
            var identity = new IdentityDto
            {
                AuthorizeUri = _identityOptions.AuthorizeUri,
                TokenUri = _identityOptions.TokenUri,
                MetadataUri = _identityOptions.MetadataUri
            };

            identity.AuthorizeUri = identity.AuthorizeUri
                .Replace("{clientId}", _identityOptions.ClientId)
                .Replace("{redirectUri}", _identityOptions.RedirectUri);

            return await Task.FromResult(identity);
        }
    }
}
