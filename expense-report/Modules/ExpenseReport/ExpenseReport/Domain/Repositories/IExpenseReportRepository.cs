using Models = ExpenseReport.Domain.Models;

namespace ExpenseReport.Domain.Repositories;

internal interface IExpenseReportRepository
{
    Task<Models.ExpenseReport?> FindReportByIdAsync(Guid id, CancellationToken ct);

    Task<Models.ExpenseReport?> FindReportByIdAndUserAsync(Guid id, Guid userId, CancellationToken ct);

    Task<IReadOnlyList<Models.ExpenseReport>> ListReportsByUserAsync(Guid userId, Models.ReportStatus? status, CancellationToken ct);

    Task<IReadOnlyList<Models.ExpenseReport>> ListAllReportsAsync(Models.ReportStatus? status, CancellationToken ct);

    Task SaveReportAsync(Models.ExpenseReport report, CancellationToken ct);

    Task DeleteReportAsync(Models.ExpenseReport report, CancellationToken ct);
}
