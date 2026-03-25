using System.Text.Json.Serialization;

namespace Authorization.Domain.Dtos
{
    public class AuthenticationDto : TokenDto
    {
        [JsonPropertyName("session_id")]
        public string? SessionId { get; set; }
    }
}
