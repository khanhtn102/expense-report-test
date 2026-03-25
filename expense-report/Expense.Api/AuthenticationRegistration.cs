using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Expense.Api
{
    public static class AuthenticationRegistration
    {
        private const string Auth0Scheme = "Auth0";
        private const string LocalJwtScheme = "LocalJwt";

        public static IServiceCollection AddCustomAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var localIssuer = configuration["Jwt:Issuer"] ?? string.Empty;

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddPolicyScheme(JwtBearerDefaults.AuthenticationScheme, "Auto", options =>
                {
                    options.ForwardDefaultSelector = context =>
                    {
                        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
                        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                        {
                            return Auth0Scheme;
                        }

                        var token = authHeader["Bearer ".Length..].Trim();

                        try
                        {
                            var handler = new JwtSecurityTokenHandler();
                            var jwt = handler.ReadJwtToken(token);
                            if (jwt.Issuer == localIssuer)
                            {
                                return LocalJwtScheme;
                            }
                        }
                        catch
                        {
                            // If token can't be read, fall back to Auth0
                        }

                        return Auth0Scheme;
                    };
                })
                .AddJwtBearer(Auth0Scheme, GetAuth0JwtBearerOptions(configuration["Identity:MetadataUri"]))
                .AddJwtBearer(LocalJwtScheme, GetLocalJwtBearerOptions(configuration));

            return services;
        }

        private static Action<JwtBearerOptions> GetAuth0JwtBearerOptions(string metaDataUri)
        {
            return options =>
            {
                options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
                    metaDataUri,
                    new OpenIdConnectConfigurationRetriever());

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = false,
                    ValidateIssuer = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                };
            };
        }

        private static Action<JwtBearerOptions> GetLocalJwtBearerOptions(IConfiguration configuration)
        {
            return options =>
            {
                var secretKey = configuration["Jwt:SecretKey"]
                    ?? throw new InvalidOperationException("Jwt:SecretKey is not configured.");

                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],
                    IssuerSigningKey = key,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                };
            };
        }
    }
}
