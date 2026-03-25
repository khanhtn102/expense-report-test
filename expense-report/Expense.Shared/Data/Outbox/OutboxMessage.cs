namespace Expense.Shared.Data.Outbox
{
    public sealed class OutboxMessage
    {
        public Guid Id { get; private set; }

        public string Type { get; private set; }

        public string Data { get; private set; }

        public DateTime OccurredOnUtc { get; private set; }

        public DateTime? ProcessedOnUtc { get; private set; }

        public OutboxMessage(string type, string data)
        {
            Id = Utils.GetNewGuid();
            Type = type;
            Data = data;
            OccurredOnUtc = DateTime.UtcNow;
        }

        public void Processed()
        {
            ProcessedOnUtc = DateTime.UtcNow;
        }
    }
}
