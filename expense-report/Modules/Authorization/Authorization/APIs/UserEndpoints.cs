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
    public class UserEndpoints : CarterModule
    {
        public UserEndpoints() : base("/api/users")
        {
            WithTags("Users");
            IncludeInOpenApi();
        }

        public override void AddRoutes(IEndpointRouteBuilder app)
        {
            // Get user by id
            app.MapGet("/{id}", [Authorize] async (Guid id, ISender sender) =>
            {
                var query = new GetUserByIdQuery(id);
                var result = await sender.Send(query);
                return result;
            })
            .Produces<UserDto>();

            // Create user
            app.MapPost("", [Authorize] async (CreateUserRequest request, ISender sender) =>
            {
                var command = new CreateUserCommand(request.FirstName, request.LastName, request.Email, request.RoleIds);
                var result = await sender.Send(command);
                return result;
            })
            .Produces(StatusCodes.Status200OK);

            // Update user
            app.MapPut("/{id}", [Authorize] async (Guid id, UpdateUserRequest request, ISender sender) =>
            {
                var command = new UpdateUserCommand(id, request.FirstName, request.LastName, request.Email, request.RoleIds);
                var result = await sender.Send(command);
                return result;
            })
            .Produces(StatusCodes.Status200OK);
        }
    }
}
