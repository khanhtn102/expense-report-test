using Authorization.Domain.Models;

namespace Authorization.Domain.Repositories
{
    public interface IJwtTokenService
    {
        string GenerateAccessToken(User user);
        string GenerateIdToken(User user);
    }
}
