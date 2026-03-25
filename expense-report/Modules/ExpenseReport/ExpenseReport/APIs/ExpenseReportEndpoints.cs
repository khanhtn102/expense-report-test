using System.Security.Claims;
using Carter;
using ExpenseReport.Command.Commands;
using ExpenseReport.Domain;
using ExpenseReport.Domain.Dtos;
using ExpenseReport.Domain.Dtos.Requests;
using ExpenseReport.Domain.Models;
using ExpenseReport.Query.Queries;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ExpenseReport.APIs;

public class ExpenseReportEndpoints : CarterModule
{
    public ExpenseReportEndpoints() : base("/api/expense-reports")
    {
        WithTags("Expense Reports");
        IncludeInOpenApi();
    }

    public override void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/", async (HttpContext ctx, ISender sender, string? status) =>
        {
            if (!TryGetUserId(ctx, out var userId))
            {
                return Results.Unauthorized();
            }

            var reportStatus = ParseStatus(status);
            var query = new ListExpenseReportsByUserQuery(userId, reportStatus);
            var result = await sender.Send(query);
            return Results.Ok(result);
        })
        .RequireAuthorization(ExpenseReportScopes.Read)
        .Produces<IReadOnlyList<ExpenseReportSummaryDto>>()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        app.MapGet("/{id:guid}", async (Guid id, HttpContext ctx, ISender sender) =>
        {
            if (!TryGetUserId(ctx, out var userId))
            {
                return Results.Unauthorized();
            }

            var query = new GetExpenseReportByIdQuery(id, userId);
            var result = await sender.Send(query);
            return Results.Ok(result);
        })
        .RequireAuthorization(ExpenseReportScopes.Read)
        .Produces<ExpenseReportDto>()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        app.MapPost("/", async (CreateExpenseReportRequest request, HttpContext ctx, ISender sender) =>
        {
            if (!TryGetUserId(ctx, out var userId))
            {
                return Results.Unauthorized();
            }

            var command = new CreateExpenseReportCommand(userId, request.Title, request.Description);
            var id = await sender.Send(command);
            return Results.Created($"/api/expense-reports/{id}", new { id });
        })
        .RequireAuthorization(ExpenseReportScopes.Create)
        .Produces(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        app.MapPut("/{id:guid}", async (Guid id, UpdateExpenseReportRequest request, HttpContext ctx, ISender sender) =>
        {
            if (!TryGetUserId(ctx, out var userId))
            {
                return Results.Unauthorized();
            }

            var command = new UpdateExpenseReportCommand(id, userId, request.Title, request.Description);
            await sender.Send(command);
            return Results.Ok();
        })
        .RequireAuthorization(ExpenseReportScopes.Update)
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        app.MapDelete("/{id:guid}", async (Guid id, HttpContext ctx, ISender sender) =>
        {
            if (!TryGetUserId(ctx, out var userId))
            {
                return Results.Unauthorized();
            }

            var command = new DeleteExpenseReportCommand(id, userId);
            await sender.Send(command);
            return Results.NoContent();
        })
        .RequireAuthorization(ExpenseReportScopes.Delete)
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        app.MapPost("/{id:guid}/submit", async (Guid id, HttpContext ctx, ISender sender) =>
        {
            if (!TryGetUserId(ctx, out var userId))
            {
                return Results.Unauthorized();
            }

            var command = new SubmitExpenseReportCommand(id, userId);
            await sender.Send(command);
            return Results.Ok();
        })
        .RequireAuthorization(ExpenseReportScopes.Submit)
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        app.MapPost("/{id:guid}/reset", async (Guid id, HttpContext ctx, ISender sender) =>
        {
            if (!TryGetUserId(ctx, out var userId))
            {
                return Results.Unauthorized();
            }

            var command = new ResetExpenseReportCommand(id, userId);
            await sender.Send(command);
            return Results.Ok();
        })
        .RequireAuthorization(ExpenseReportScopes.Reset)
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static bool TryGetUserId(HttpContext ctx, out Guid userId)
    {
        var claim = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }

    private static ReportStatus? ParseStatus(string? status)
    {
        if (Enum.TryParse<ReportStatus>(status, ignoreCase: true, out var result))
        {
            return result;
        }

        return null;
    }
}
