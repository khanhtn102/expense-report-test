namespace Authorization.Domain.Models
{
    public class Function
    {
        public string Scope { get; private set; }

        public virtual ICollection<RoleFunction> RoleFunctions { get; private set; }

        internal static Function Create(string scope) => new Function { Scope = scope };
    }
}
