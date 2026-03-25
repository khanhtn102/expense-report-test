namespace Authorization.Domain.Models
{
    public class RoleFunction
    {
        public Guid RoleId { get; set; }

        public Role Role { get; set; }

        public string Scope { get; set; }

        public Function Function { get; set; }
    }
}
