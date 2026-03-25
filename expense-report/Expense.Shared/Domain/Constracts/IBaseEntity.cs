namespace Expense.Shared.Domain.Constracts
{
    public interface IBaseEntity : IEntity
    {
        public DateTime CreatedAt { get; set; }

        public string? CreatedBy { get; set; }
    }
}
