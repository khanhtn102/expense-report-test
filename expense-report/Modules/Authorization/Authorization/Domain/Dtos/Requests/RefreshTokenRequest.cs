namespace Authorization.Domain.Dtos.Requests
{
    public class RefreshTokenRequest
    {
        public string RefreshToken { get; set; }
        public string SessionId { get; set; }
    }
}
