using Expense.Shared;
using Expense.Shared.Domain;

namespace Authorization.Domain.Models
{
    public class Role : AuditEntity<Guid>
    {
        public string Name { get; private set; }

        public virtual ICollection<UserRole> UserRoles { get; private set; }

        public virtual ICollection<RoleFunction> RoleFunctions { get; private set; }

        internal static Role Create(string name) => new Role
        {
            Id = Utils.GetNewGuid(),
            Name = name
        };
    }
}
