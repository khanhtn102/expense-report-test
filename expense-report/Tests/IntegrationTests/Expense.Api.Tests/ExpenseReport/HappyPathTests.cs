using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Expense.Api.Tests.Infrastructure;
using Xunit;

namespace Expense.Api.Tests.ExpenseReport;

/// <summary>
/// Integration test covering the key happy path: DRAFT → SUBMITTED → APPROVED.
/// Uses SQLite in-memory via ExpenseApiFactory. No external dependencies required.
/// </summary>
public sealed class HappyPathTests(ExpenseApiFactory factory)
    : IClassFixture<ExpenseApiFactory>
{
    private readonly HttpClient _client = factory.CreateAuthenticatedClient();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Fact]
    public async Task CreateSubmitApprove_HappyPath_ReportIsApproved()
    {
        // ── Step 1: Create a DRAFT report ──────────────────────────────────────
        var createResponse = await _client.PostAsJsonAsync("/api/expense-reports", new
        {
            title = "Q1 Business Travel",
            description = "Conference flights and hotel",
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createBody = await createResponse.Content.ReadAsStringAsync();
        var createDoc = JsonDocument.Parse(createBody);
        var reportId = createDoc.RootElement.GetProperty("id").GetGuid();

        Assert.NotEqual(Guid.Empty, reportId);

        // ── Step 1b: Add an expense item (required before submitting) ───────────
        var addItemResponse = await _client.PostAsJsonAsync($"/api/expense-reports/{reportId}/items", new
        {
            amount = 150.00m,
            currency = "USD",
            category = "Travel",
            merchantName = "Delta Airlines",
            transactionDate = "2024-03-15",
        });

        Assert.Equal(HttpStatusCode.Created, addItemResponse.StatusCode);

        // ── Step 2: Submit the report (DRAFT → SUBMITTED) ──────────────────────
        var submitResponse = await _client.PostAsync($"/api/expense-reports/{reportId}/submit", null);

        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);

        // ── Step 3: Admin approves the report (SUBMITTED → APPROVED) ───────────
        var approveResponse = await _client.PostAsync($"/api/admin/expense-reports/{reportId}/approve", null);

        Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);

        // ── Step 4: Verify final state is APPROVED ─────────────────────────────
        var getResponse = await _client.GetAsync($"/api/admin/expense-reports/{reportId}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var getBody = await getResponse.Content.ReadAsStringAsync();
        var getDoc = JsonDocument.Parse(getBody);
        var status = getDoc.RootElement.GetProperty("status").GetString();

        Assert.Equal("Approved", status);
    }

    [Fact]
    public async Task CreateReport_WithoutSessionId_Returns401()
    {
        var clientWithoutSession = factory.CreateClient();
        clientWithoutSession.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "test-token");

        var response = await clientWithoutSession.PostAsJsonAsync("/api/expense-reports", new
        {
            title = "No session report",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteReport_WhenNotInDraft_Returns400OrBusinessException()
    {
        // Create and submit a report — it is no longer DRAFT
        var createResponse = await _client.PostAsJsonAsync("/api/expense-reports", new
        {
            title = "Non-draft report",
            description = (string?)null,
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createBody = await createResponse.Content.ReadAsStringAsync();
        var reportId = JsonDocument.Parse(createBody).RootElement.GetProperty("id").GetGuid();

        // Add an item so submit is allowed
        await _client.PostAsJsonAsync($"/api/expense-reports/{reportId}/items", new
        {
            amount = 50.00m,
            currency = "USD",
            category = "Meals",
            merchantName = "Starbucks",
            transactionDate = "2024-03-15",
        });

        var submitResult = await _client.PostAsync($"/api/expense-reports/{reportId}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResult.StatusCode);

        // Attempt to delete a SUBMITTED report — must be rejected with 400 (BusinessException)
        var deleteResponse = await _client.DeleteAsync($"/api/expense-reports/{reportId}");

        Assert.Equal(HttpStatusCode.BadRequest, deleteResponse.StatusCode);
    }
}
