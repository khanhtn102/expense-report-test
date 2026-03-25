using Expense.Shared.Exceptions;
using ExpenseReport.Domain.Models;
using Xunit;
using Models = ExpenseReport.Domain.Models;

namespace Expense.Domain.Tests.ExpenseReport;

public sealed class StateMachineTests
{
    // ──────────────────────────────────────────────
    // Helpers
    // ──────────────────────────────────────────────

    private static Models.ExpenseReport CreateDraftReport() =>
        Models.ExpenseReport.Create(Guid.NewGuid(), "Business Trip Q1", null);

    private static Models.ExpenseReport CreateSubmittedReport()
    {
        var report = CreateDraftReport();
        report.Submit();
        return report;
    }

    private static Models.ExpenseReport CreateApprovedReport()
    {
        var report = CreateSubmittedReport();
        report.Approve();
        return report;
    }

    private static Models.ExpenseReport CreateRejectedReport()
    {
        var report = CreateSubmittedReport();
        report.Reject();
        return report;
    }

    private static void AddItem(Models.ExpenseReport report) =>
        report.RecordExpense(100m, "USD", "Travel", "Airline", new DateOnly(2024, 3, 1));

    // ──────────────────────────────────────────────
    // Valid transitions
    // ──────────────────────────────────────────────

    [Fact]
    public void Submit_WhenStatusIsDraft_TransitionsToSubmitted()
    {
        var report = CreateDraftReport();

        report.Submit();

        Assert.Equal(ReportStatus.Submitted, report.Status);
    }

    [Fact]
    public void Approve_WhenStatusIsSubmitted_TransitionsToApproved()
    {
        var report = CreateSubmittedReport();

        report.Approve();

        Assert.Equal(ReportStatus.Approved, report.Status);
    }

    [Fact]
    public void Reject_WhenStatusIsSubmitted_TransitionsToRejected()
    {
        var report = CreateSubmittedReport();

        report.Reject();

        Assert.Equal(ReportStatus.Rejected, report.Status);
    }

    [Fact]
    public void ResetToDraft_WhenStatusIsRejected_TransitionsToDraft()
    {
        var report = CreateRejectedReport();

        report.ResetToDraft();

        Assert.Equal(ReportStatus.Draft, report.Status);
    }

    // ──────────────────────────────────────────────
    // Invalid transitions — Submit
    // ──────────────────────────────────────────────

    [Fact]
    public void Submit_WhenStatusIsSubmitted_ThrowsBusinessException()
    {
        var report = CreateSubmittedReport();

        Assert.Throws<BusinessException>(() => report.Submit());
    }

    [Fact]
    public void Submit_WhenStatusIsApproved_ThrowsBusinessException()
    {
        var report = CreateApprovedReport();

        Assert.Throws<BusinessException>(() => report.Submit());
    }

    [Fact]
    public void Submit_WhenStatusIsRejected_ThrowsBusinessException()
    {
        var report = CreateRejectedReport();

        Assert.Throws<BusinessException>(() => report.Submit());
    }

    // ──────────────────────────────────────────────
    // Invalid transitions — Approve
    // ──────────────────────────────────────────────

    [Fact]
    public void Approve_WhenStatusIsDraft_ThrowsBusinessException()
    {
        var report = CreateDraftReport();

        Assert.Throws<BusinessException>(() => report.Approve());
    }

    [Fact]
    public void Approve_WhenStatusIsRejected_ThrowsBusinessException()
    {
        var report = CreateRejectedReport();

        Assert.Throws<BusinessException>(() => report.Approve());
    }

    // ──────────────────────────────────────────────
    // Invalid transitions — Reject
    // ──────────────────────────────────────────────

    [Fact]
    public void Reject_WhenStatusIsDraft_ThrowsBusinessException()
    {
        var report = CreateDraftReport();

        Assert.Throws<BusinessException>(() => report.Reject());
    }

    [Fact]
    public void Reject_WhenStatusIsApproved_ThrowsBusinessException()
    {
        var report = CreateApprovedReport();

        Assert.Throws<BusinessException>(() => report.Reject());
    }

    // ──────────────────────────────────────────────
    // APPROVED is terminal
    // ──────────────────────────────────────────────

    [Fact]
    public void Approve_WhenAlreadyApproved_ThrowsBusinessException()
    {
        var report = CreateApprovedReport();

        Assert.Throws<BusinessException>(() => report.Approve());
    }

    [Fact]
    public void Reject_WhenAlreadyApproved_ThrowsBusinessException()
    {
        var report = CreateApprovedReport();

        Assert.Throws<BusinessException>(() => report.Reject());
    }

    [Fact]
    public void ResetToDraft_WhenStatusIsApproved_ThrowsBusinessException()
    {
        var report = CreateApprovedReport();

        Assert.Throws<BusinessException>(() => report.ResetToDraft());
    }

    // ──────────────────────────────────────────────
    // Invalid transitions — ResetToDraft
    // ──────────────────────────────────────────────

    [Fact]
    public void ResetToDraft_WhenStatusIsDraft_ThrowsBusinessException()
    {
        var report = CreateDraftReport();

        Assert.Throws<BusinessException>(() => report.ResetToDraft());
    }

    [Fact]
    public void ResetToDraft_WhenStatusIsSubmitted_ThrowsBusinessException()
    {
        var report = CreateSubmittedReport();

        Assert.Throws<BusinessException>(() => report.ResetToDraft());
    }

    // ──────────────────────────────────────────────
    // Item operations blocked outside DRAFT
    // ──────────────────────────────────────────────

    [Fact]
    public void RecordExpense_WhenStatusIsDraft_AddsItem()
    {
        var report = CreateDraftReport();

        AddItem(report);

        Assert.Single(report.Items);
    }

    [Fact]
    public void RecordExpense_WhenStatusIsSubmitted_ThrowsBusinessException()
    {
        var report = CreateSubmittedReport();

        Assert.Throws<BusinessException>(() => AddItem(report));
    }

    [Fact]
    public void RecordExpense_WhenStatusIsApproved_ThrowsBusinessException()
    {
        var report = CreateApprovedReport();

        Assert.Throws<BusinessException>(() => AddItem(report));
    }

    [Fact]
    public void CorrectExpense_WhenStatusIsNotDraft_ThrowsBusinessException()
    {
        var report = CreateDraftReport();
        AddItem(report);
        var itemId = report.Items[0].Id;

        report.Submit();

        Assert.Throws<BusinessException>(() =>
            report.CorrectExpense(itemId, 200m, "USD", "Travel", "Airline", new DateOnly(2024, 3, 1)));
    }

    [Fact]
    public void RemoveExpense_WhenStatusIsNotDraft_ThrowsBusinessException()
    {
        var report = CreateDraftReport();
        AddItem(report);
        var itemId = report.Items[0].Id;

        report.Submit();

        Assert.Throws<BusinessException>(() => report.RemoveExpense(itemId));
    }

    // ──────────────────────────────────────────────
    // TotalAmount recalculation
    // ──────────────────────────────────────────────

    [Fact]
    public void RecordExpense_RecalculatesTotalAmount()
    {
        var report = CreateDraftReport();

        report.RecordExpense(100m, "USD", "Travel", "Airline", new DateOnly(2024, 3, 1));
        report.RecordExpense(50m, "USD", "Meals", "Restaurant", new DateOnly(2024, 3, 2));

        Assert.Equal(150m, report.TotalAmount);
    }

    [Fact]
    public void CorrectExpense_RecalculatesTotalAmount()
    {
        var report = CreateDraftReport();
        AddItem(report);
        var itemId = report.Items[0].Id;

        report.CorrectExpense(itemId, 250m, "USD", "Travel", "Airline", new DateOnly(2024, 3, 1));

        Assert.Equal(250m, report.TotalAmount);
    }

    [Fact]
    public void RemoveExpense_RecalculatesTotalAmount()
    {
        var report = CreateDraftReport();
        report.RecordExpense(100m, "USD", "Travel", "Airline", new DateOnly(2024, 3, 1));
        report.RecordExpense(50m, "USD", "Meals", "Restaurant", new DateOnly(2024, 3, 2));
        var itemId = report.Items[0].Id;

        report.RemoveExpense(itemId);

        Assert.Equal(50m, report.TotalAmount);
    }

    [Fact]
    public void TotalAmount_IsZero_WhenNoItemsExist()
    {
        var report = CreateDraftReport();

        Assert.Equal(0m, report.TotalAmount);
    }
}
