using Expense.Shared;
using Expense.Shared.Domain;
using Expense.Shared.Exceptions;

namespace Authorization.Domain.Models
{
    public class User : Aggregate<Guid>
    {
        public string FirstName { get; private set; }

        public string LastName { get; private set; }

        public string Email { get; private set; }

        public virtual ICollection<UserRole> UserRoles { get; private set; }

        public virtual UserCredential? Credential { get; private set; }

        public static User Create(string firstName, string lastName, string email)
        {
            return new User
            {
                Id = Utils.GetNewGuid(),
                FirstName = firstName,
                LastName = lastName,
                Email = email
            };
        }

        public void AssginRoles(List<Guid> roleIds)
        {
            if (UserRoles == null)
            {
                UserRoles = new List<UserRole>();
            }

            UserRoles = roleIds.Select(roleId => new UserRole { UserId = Id, RoleId = roleId }).ToList();
        }

        public void RegisterCredential(string hashedPassword)
        {
            if (Credential is not null)
            {
                throw new BusinessException("Credential already exists for this user.");
            }

            Credential = UserCredential.Create(Id, hashedPassword);
        }

        public void Update(string firstName, string lastName, string email, List<Guid> roleIds)
        {
            FirstName = firstName;
            LastName = lastName;
            Email = email;

            // if the role is null or empty, then remove all roles
            if (roleIds.IsNullOrEmpty())
            {
                UserRoles = null;
            }
            else
            {
                AssginRoles(roleIds);
            }
        }
    }
}
