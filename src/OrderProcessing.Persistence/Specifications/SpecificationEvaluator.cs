using Microsoft.EntityFrameworkCore;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Persistence.Specifications;

public static class SpecificationEvaluator
{
    public static IQueryable<T> Apply<T>(IQueryable<T> query, Specification<T> specification) where T : class
    {
        return query.Where(specification.ToExpression());
    }
}
