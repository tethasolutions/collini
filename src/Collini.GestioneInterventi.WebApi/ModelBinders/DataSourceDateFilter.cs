using Kendo.Mvc;
using Kendo.Mvc.UI;
using Microsoft.AspNetCore.Mvc.Filters;
using FilterDescriptor = Kendo.Mvc.FilterDescriptor;

namespace Collini.GestioneInterventi.WebApi.ModelBinders;

/// <summary>
/// I filtri per data delle griglie Kendo arrivano come <see cref="DateTime"/>, mentre le date dei modelli sono
/// <see cref="DateTimeOffset"/>: senza conversione la query fallisce. Le date scelte senza orario valgono per
/// l'intera giornata.
/// </summary>
public class DataSourceDateFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        foreach (var request in context.ActionArguments.Values.OfType<DataSourceRequest>())
        {
            if (request.Filters != null)
            {
                Normalize(request.Filters);
            }
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }

    private static void Normalize(IList<IFilterDescriptor> filters)
    {
        for (var i = 0; i < filters.Count; i++)
        {
            switch (filters[i])
            {
                case CompositeFilterDescriptor composite:
                    Normalize(composite.FilterDescriptors);
                    break;
                case FilterDescriptor { Value: DateTime value } filter:
                    filters[i] = ToDateTimeOffset(filter.Member, filter.Operator, value);
                    break;
            }
        }
    }

    private static IFilterDescriptor ToDateTimeOffset(string member, FilterOperator op, DateTime value)
    {
        // l'orario inviato dal browser è quello locale
        var date = new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Local));

        if (value.TimeOfDay != TimeSpan.Zero)
        {
            return new FilterDescriptor(member, op, date);
        }

        var nextDay = new DateTimeOffset(DateTime.SpecifyKind(value.AddDays(1), DateTimeKind.Local));

        return op switch
        {
            FilterOperator.IsEqualTo => Composite(FilterCompositionLogicalOperator.And,
                new FilterDescriptor(member, FilterOperator.IsGreaterThanOrEqualTo, date),
                new FilterDescriptor(member, FilterOperator.IsLessThan, nextDay)),
            FilterOperator.IsNotEqualTo => Composite(FilterCompositionLogicalOperator.Or,
                new FilterDescriptor(member, FilterOperator.IsLessThan, date),
                new FilterDescriptor(member, FilterOperator.IsGreaterThanOrEqualTo, nextDay),
                new FilterDescriptor(member, FilterOperator.IsNull, null)),
            FilterOperator.IsGreaterThan => new FilterDescriptor(member, FilterOperator.IsGreaterThanOrEqualTo, nextDay),
            FilterOperator.IsLessThanOrEqualTo => new FilterDescriptor(member, FilterOperator.IsLessThan, nextDay),
            _ => new FilterDescriptor(member, op, date)
        };
    }

    private static CompositeFilterDescriptor Composite(FilterCompositionLogicalOperator logicalOperator,
        params FilterDescriptor[] filters)
    {
        var composite = new CompositeFilterDescriptor { LogicalOperator = logicalOperator };

        foreach (var filter in filters)
        {
            composite.FilterDescriptors.Add(filter);
        }

        return composite;
    }
}
