using Authorization.Command.Commands;
using Authorization.Domain.Dtos;
using Authorization.Domain.Dtos.Requests;
using Carter;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Authorization.APIs
{
    public class CredentialEndpoints : CarterModule
    {
        public CredentialEndpoints() : base("/api/auth/credential")
        {
            WithTags("Credential Authentication");
            IncludeInOpenApi();
        }

        public override void AddRoutes(IEndpointRouteBuilder app)
        {
            app.MapPost("/register", async (RegisterCredentialRequest request, ISender sender) =>
            {
                var command = new RegisterCredentialCommand(request.Email, request.Password);
                await sender.Send(command).ConfigureAwait(false);
                return Results.Created();
            })
            .Produces(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);

            app.MapPost("/signin", async (CredentialSignInRequest request, ISender sender) =>
            {
                var command = new CredentialSignInCommand(request.Email, request.Password);
                var result = await sender.Send(command).ConfigureAwait(false);
                return Results.Ok(result);
            })
            .Produces<AuthenticationDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
        }
    }
}
