using Authorization.Domain.Dtos;
using Expense.Shared.Data.Repositories;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Authorization.Domain.Repositories
{
    public interface IAuthenticationRepository : IRepository
    {
        Task<OpenIdConnectConfiguration> GetOpenIdConnectConfigurationAsync();
        Task<TokenDto> ExchangeTokenAsync(string code);
        Task<TokenDto> RefreshTokenAsync(string refreshToken);
    }
}
