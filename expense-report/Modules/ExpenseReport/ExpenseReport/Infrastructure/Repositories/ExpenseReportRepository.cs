using ExpenseReport.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Models = ExpenseReport.Domain.Models;

namespace ExpenseReport.Infrastructure.Repositories;

internal sealed class ExpenseReportRepository(ExpenseReportContext context) : IExpenseReportRepository
{
    public async Task<Models.ExpenseReport?> FindReportByIdAsync(Guid id, CancellationToken ct)
    {
        return await context.ExpenseReports
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public async Task<Models.ExpenseReport?> FindReportByIdAndUserAsync(Guid id, Guid userId, CancellationToken ct)
    {
        return await context.ExpenseReports
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, ct);
    }

    public async Task<IReadOnlyList<Models.ExpenseReport>> ListReportsByUserAsync(Guid userId, Models.ReportStatus? status, CancellationToken ct)
    {
        var query = context.ExpenseReports
            .Where(r => r.UserId == userId);

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Models.ExpenseReport>> ListAllReportsAsync(Models.ReportStatus? status, CancellationToken ct)
    {
        var query = context.ExpenseReports.AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task SaveReportAsync(Models.ExpenseReport report, CancellationToken ct)
    {
        if (context.Entry(report).State == EntityState.Detached)
        {
            context.ExpenseReports.Add(report);
        }

        await context.SaveChangesAsync(ct);
    }

    public async Task DeleteReportAsync(Models.ExpenseReport report, CancellationToken ct)
    {
        context.ExpenseReports.Remove(report);
        await context.SaveChangesAsync(ct);
    }
}
