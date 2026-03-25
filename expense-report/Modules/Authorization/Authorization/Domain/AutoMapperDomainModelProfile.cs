using Authorization.Domain.Dtos;
using AutoMapper;

namespace Authorization.Domain
{
    public class AutoMapperDomainModelProfile : Profile
    {
        public AutoMapperDomainModelProfile()
        {
            CreateMap<TokenDto, AuthenticationDto>();
        }
    }
}
