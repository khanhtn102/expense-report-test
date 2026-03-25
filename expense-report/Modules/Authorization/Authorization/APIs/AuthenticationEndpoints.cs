using Authorization.Command.Commands;
using Authorization.Domain.Dtos;
using Authorization.Domain.Dtos.Requests;
using Authorization.Query.Queries;
using Carter;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Authorization.APIs
{
    public class AuthenticationEndpoints : CarterModule
    {
        public AuthenticationEndpoints() : base("/api/auth")
        {
            WithTags("Authentication");
            IncludeInOpenApi();
        }

        public override void AddRoutes(IEndpointRouteBuilder app)
        {
            app.MapGet("/identity-configuration", async (ISender sender) =>
            {
                var query = new GetIdentityConfigurationQuery();
                var result = await sender.Send(query).ConfigureAwait(false);
                return result;
            })
            .Produces<IdentityDto>();

            app.MapPost("/signin", async (SignInRequest request, ISender sender) =>
            {
                var command = new SignInCommand(request.Code);
                var result = await sender.Send(command).ConfigureAwait(false);
                return result;
            })
            .Produces<AuthenticationDto>();

            app.MapGet("/scopes", [Authorize] async (HttpContext httpContext, ISender sender) =>
            {
                // Extract email from authenticated user's token claims
                var email = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
                            ?? httpContext.User.FindFirst("email")?.Value;

                if (string.IsNullOrEmpty(email))
                {
                    return Results.Unauthorized();
                }

                var query = new GetUserScopesQuery(email);
                var result = await sender.Send(query).ConfigureAwait(false);

                if (result == null || !result.Any())
                {
                    return Results.NotFound("No scopes available for user");
                }

                return Results.Ok(result);
            })
            .Produces<List<string>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

            app.MapPost("/logout", [Authorize] async (LogoutRequest request, ISender sender) =>
            {
                if (string.IsNullOrEmpty(request.SessionId))
                {
                    return Results.BadRequest("Session ID is required");
                }

                var command = new LogoutCommand(request.SessionId);
                var result = await sender.Send(command).ConfigureAwait(false);

                if (!result)
                {
                    return Results.BadRequest("Failed to logout");
                }

                return Results.Ok(new { message = "Logged out successfully" });
            })
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

            app.MapPost("/refresh-token", async (RefreshTokenRequest request, ISender sender) =>
            {
                if (string.IsNullOrEmpty(request.RefreshToken) || string.IsNullOrEmpty(request.SessionId))
                {
                    return Results.BadRequest("Refresh token and session ID are required");
                }

                var command = new RefreshTokenCommand(request.RefreshToken, request.SessionId);
                var result = await sender.Send(command).ConfigureAwait(false);

                if (result == null)
                {
                    return Results.BadRequest("Failed to refresh token");
                }

                return Results.Ok(result);
            })
            .Produces<AuthenticationDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
        }
    }
}
