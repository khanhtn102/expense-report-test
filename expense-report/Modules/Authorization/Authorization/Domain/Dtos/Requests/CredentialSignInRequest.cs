namespace Authorization.Domain.Dtos.Requests
{
    public class CredentialSignInRequest
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }
}
