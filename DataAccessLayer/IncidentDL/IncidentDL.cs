using CommonDataLayer.DTO;
using CommonDataLayer.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer
{
    public class IncidentDL : BaseDL<Incident>, IIncidentDL
    {
        private readonly CondoContext _condoContext;
        private readonly DbSet<Incident> _dbSet;
        public IncidentDL(CondoContext condoContext) : base(condoContext)
        {
            _condoContext = condoContext;
            _dbSet = condoContext.Set<Incident>();
        }

        public override FilterResult<Incident> FilterData(FilterData filterData)
        {
            // Không trả lại sự cố đã xóa mềm và áp dụng cùng cách sắp xếp
            // với các màn hình quản trị khác.
            var query = _dbSet
                .Where(x => !x.IsDeleted)
                .AsQueryable();

            query = query.Include(x => x.Apartment)
                .Include(a => a.Resident)
                    .ThenInclude(ax => ax.Account);

            query = ApplyOrdering(
                query,
                filterData.SortName,
                filterData.SortMethod);

            if (filterData.Conditions?.Any() == true)
            {
                foreach (var condition in filterData.Conditions)
                {
                    if (condition.Key == "Status")
                    {
                        if (condition.IncidentStatusValue.HasValue)
                        {
                            query = query.Where(r =>
                                r.Status == condition.IncidentStatusValue.Value);
                        }
                    }
                    else if (condition.GuidValue != null)
                    {
                        var lambda = CreateLambda(condition.Key, condition.GuidValue);
                        query = query.Where(lambda);
                    }
                    else if (condition.Value != null)
                    {
                        var lambda = CreateLambda(condition.Key, condition.Value, "Contains");
                        query = query.Where(lambda);
                    }
                }
            }

            FilterResult<Incident> filterResult = new FilterResult<Incident>();

            filterResult.TotalRecords = query.Count();

            if (filterData.Page != 0)
            {
                query = query.Skip((filterData.Page - 1) * filterData.Limit).Take(filterData.Limit);
            }

            filterResult.Results = query.ToList();

            return filterResult;
        }
    }
}
