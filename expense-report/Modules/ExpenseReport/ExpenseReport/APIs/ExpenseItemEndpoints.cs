using System.Security.Claims;
using Carter;
using ExpenseReport.Command.Commands;
using ExpenseReport.Domain;
using ExpenseReport.Domain.Dtos.Requests;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ExpenseReport.APIs;

public class ExpenseItemEndpoints : CarterModule
{
    public ExpenseItemEndpoints() : base("/api/expense-reports/{reportId:guid}/items")
    {
        WithTags("Expense Items");
        IncludeInOpenApi();
    }

    public override void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/", async (Guid reportId, AddExpenseItemRequest request, HttpContext ctx, ISender sender) =>
        {
            if (!TryGetUserId(ctx, out var userId))
            {
                return Results.Unauthorized();
            }

            var command = new AddExpenseItemCommand(
                reportId,
                userId,
                request.Amount,
                request.Currency,
                request.Category,
                request.MerchantName,
                request.TransactionDate);

            await sender.Send(command);
            return Results.Created($"/api/expense-reports/{reportId}/items", null);
        })
        .RequireAuthorization(ExpenseItemScopes.Create)
        .Produces(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        app.MapPut("/{itemId:guid}", async (Guid reportId, Guid itemId, UpdateExpenseItemRequest request, HttpContext ctx, ISender sender) =>
        {
            if (!TryGetUserId(ctx, out var userId))
            {
                return Results.Unauthorized();
            }

            var command = new UpdateExpenseItemCommand(
                itemId,
                reportId,
                userId,
                request.Amount,
                request.Currency,
                request.Category,
                request.MerchantName,
                request.TransactionDate);

            await sender.Send(command);
            return Results.Ok();
        })
        .RequireAuthorization(ExpenseItemScopes.Update)
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        app.MapDelete("/{itemId:guid}", async (Guid reportId, Guid itemId, HttpContext ctx, ISender sender) =>
        {
            if (!TryGetUserId(ctx, out var userId))
            {
                return Results.Unauthorized();
            }

            var command = new RemoveExpenseItemCommand(itemId, reportId, userId);
            await sender.Send(command);
            return Results.NoContent();
        })
        .RequireAuthorization(ExpenseItemScopes.Delete)
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static bool TryGetUserId(HttpContext ctx, out Guid userId)
    {
        var claim = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}
