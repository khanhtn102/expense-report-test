namespace Authorization.Domain.Dtos
{
    public class IdentityDto
    {
        public string AuthorizeUri { get; set; }
        public string TokenUri { get; set; }
        public string MetadataUri { get; set; }
    }
}
