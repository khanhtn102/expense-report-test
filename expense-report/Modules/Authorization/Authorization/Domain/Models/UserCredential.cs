using Expense.Shared;
using Expense.Shared.Domain;

namespace Authorization.Domain.Models
{
    public class UserCredential : AuditEntity<Guid>
    {
        public Guid UserId { get; private set; }

        public string PasswordHash { get; private set; }

        public virtual User User { get; private set; }

        private UserCredential()
        {
        }

        public static UserCredential Create(Guid userId, string passwordHash)
        {
            return new UserCredential
            {
                Id = Utils.GetNewGuid(),
                UserId = userId,
                PasswordHash = passwordHash
            };
        }
    }
}
