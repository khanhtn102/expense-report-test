using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text.Json;
using Authorization.Domain.Dtos;
using Authorization.Domain.Repositories;
using Expense.Shared.Consts;
using Expense.Shared.Consts.Caching;
using Expense.Shared.Exceptions;
using Expense.Shared.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Authorization.Infrastructure.Repositories
{
    public class AuthenticationRepository : IAuthenticationRepository
    {
        private readonly IMemoryCache _cache;
        private readonly IdentityOption _identitySetting;
        private readonly IHttpClientFactory _httpClientFactory;

        public AuthenticationRepository(
            IMemoryCache memoryCache,
            IOptions<IdentityOption> identityOptions,
            IHttpClientFactory httpClientFactory)
        {
            _cache = memoryCache;
            _identitySetting = identityOptions.Value;
            _httpClientFactory = httpClientFactory;
        }

        public async Task<OpenIdConnectConfiguration> GetOpenIdConnectConfigurationAsync()
        {
            var cacheKey = CacheKey.OpenIdConfiguration;

            if (!_cache.TryGetValue(cacheKey, out OpenIdConnectConfiguration openIdConfiguration))
            {
                var configurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(_identitySetting.MetadataUri, new OpenIdConnectConfigurationRetriever());
                openIdConfiguration = await configurationManager.GetConfigurationAsync().ConfigureAwait(false);

                _cache.Set(cacheKey, openIdConfiguration, TimeSpan.FromMinutes(CacheExpiry.OneDay));
            }

            return openIdConfiguration;
        }

        public async Task<TokenDto> ExchangeTokenAsync(string code)
        {
            var openIdConfiguration = await GetOpenIdConnectConfigurationAsync().ConfigureAwait(false);

            var body = new
            {
                grant_type = "authorization_code",
                client_id = _identitySetting.ClientId,
                client_secret = _identitySetting.ClientSecret,
                code = code,
                redirect_uri = _identitySetting.RedirectUri
            };
            var content = new StringContent(JsonSerializer.Serialize(body));
            content.Headers.ContentType = new MediaTypeHeaderValue(MediaTypeNames.Application.Json);

            using var client = _httpClientFactory.CreateClient(HttpClientName.Auth0Client);
            using var request = new HttpRequestMessage();
            request.Content = content;
            request.Method = HttpMethod.Post;
            request.RequestUri = new Uri(openIdConfiguration.TokenEndpoint);

            var response = await client.SendAsync(request).ConfigureAwait(false);
            var responseContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                return JsonSerializer.Deserialize<AuthenticationDto>(responseContent);
            }

            throw new RepositoryException($"Service call error! | Status: [{(int)response.StatusCode}] | Content: [{responseContent}]");
        }

        public async Task<TokenDto> RefreshTokenAsync(string refreshToken)
        {
            var openIdConfiguration = await GetOpenIdConnectConfigurationAsync().ConfigureAwait(false);

            var body = new
            {
                grant_type = "refresh_token",
                client_id = _identitySetting.ClientId,
                client_secret = _identitySetting.ClientSecret,
                refresh_token = refreshToken
            };
            var content = new StringContent(JsonSerializer.Serialize(body));
            content.Headers.ContentType = new MediaTypeHeaderValue(MediaTypeNames.Application.Json);

            using var client = _httpClientFactory.CreateClient(HttpClientName.Auth0Client);
            using var request = new HttpRequestMessage();
            request.Content = content;
            request.Method = HttpMethod.Post;
            request.RequestUri = new Uri(openIdConfiguration.TokenEndpoint);

            var response = await client.SendAsync(request).ConfigureAwait(false);
            var responseContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                return JsonSerializer.Deserialize<TokenDto>(responseContent);
            }

            throw new RepositoryException($"Token refresh error! | Status: [{(int)response.StatusCode}] | Content: [{responseContent}]");
        }
    }
}
