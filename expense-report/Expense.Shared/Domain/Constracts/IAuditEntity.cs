namespace Expense.Shared.Domain.Constracts
{
    public interface IAuditEntity : IBaseEntity
    {
        public DateTime? UpdatedAt { get; set; }

        public string? UpdatedBy { get; set; }

        public bool IsDeleted { get; set; }
    }
}
