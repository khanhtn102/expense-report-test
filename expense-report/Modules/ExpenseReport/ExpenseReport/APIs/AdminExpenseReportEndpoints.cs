using Carter;
using ExpenseReport.Command.Commands;
using ExpenseReport.Domain;
using ExpenseReport.Domain.Dtos;
using ExpenseReport.Domain.Models;
using ExpenseReport.Query.Queries;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ExpenseReport.APIs;

public class AdminExpenseReportEndpoints : CarterModule
{
    public AdminExpenseReportEndpoints() : base("/api/admin/expense-reports")
    {
        WithTags("Admin - Expense Reports");
        IncludeInOpenApi();
    }

    public override void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/", async (ISender sender, string? status) =>
        {
            var reportStatus = ParseStatus(status);
            var query = new ListAllExpenseReportsQuery(reportStatus);
            var result = await sender.Send(query);
            return Results.Ok(result);
        })
        .RequireAuthorization(ExpenseReportScopes.ReadAll)
        .Produces<IReadOnlyList<ExpenseReportSummaryDto>>();

        app.MapGet("/{id:guid}", async (Guid id, ISender sender) =>
        {
            var query = new GetExpenseReportByIdQuery(id, UserId: null);
            var result = await sender.Send(query);
            return Results.Ok(result);
        })
        .RequireAuthorization(ExpenseReportScopes.ReadAll)
        .Produces<ExpenseReportDto>();

        app.MapPost("/{id:guid}/approve", async (Guid id, ISender sender) =>
        {
            var command = new ApproveExpenseReportCommand(id);
            await sender.Send(command);
            return Results.Ok();
        })
        .RequireAuthorization(ExpenseReportScopes.Approve)
        .Produces(StatusCodes.Status200OK);

        app.MapPost("/{id:guid}/reject", async (Guid id, ISender sender) =>
        {
            var command = new RejectExpenseReportCommand(id);
            await sender.Send(command);
            return Results.Ok();
        })
        .RequireAuthorization(ExpenseReportScopes.Reject)
        .Produces(StatusCodes.Status200OK);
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
