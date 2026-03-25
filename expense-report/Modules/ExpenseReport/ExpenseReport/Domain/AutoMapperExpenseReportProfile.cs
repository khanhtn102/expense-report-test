using AutoMapper;
using ExpenseReport.Domain.Dtos;
using Models = ExpenseReport.Domain.Models;

namespace ExpenseReport.Domain;

public sealed class AutoMapperExpenseReportProfile : Profile
{
    public AutoMapperExpenseReportProfile()
    {
        CreateMap<Models.ExpenseItem, ExpenseItemDto>();

        CreateMap<Models.ExpenseReport, ExpenseReportDto>()
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()))
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.Items));

        CreateMap<Models.ExpenseReport, ExpenseReportSummaryDto>()
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()));
    }
}
