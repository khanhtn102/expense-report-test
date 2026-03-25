namespace ExpenseReport.Domain;

public static class ExpenseReportScopes
{
    public const string Create = "expense-reports:create";
    public const string Read = "expense-reports:read";
    public const string Update = "expense-reports:update";
    public const string Delete = "expense-reports:delete";
    public const string Submit = "expense-reports:submit";
    public const string Reset = "expense-reports:reset";
    public const string ReadAll = "expense-reports:read-all";
    public const string Approve = "expense-reports:approve";
    public const string Reject = "expense-reports:reject";
}
