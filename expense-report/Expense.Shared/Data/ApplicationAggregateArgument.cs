using AutoMapper;
using Microsoft.EntityFrameworkCore;

namespace Expense.Shared.Data
{
    public class ApplicationAggregateArgument<TDataContext> where TDataContext : DbContext
    {
        public TDataContext Context { get; }

        public IMapper Mapper { get; }

        public ApplicationAggregateArgument(TDataContext context, IMapper mapper)
        {
            Context = context;
            Mapper = mapper;
        }
    }
}
