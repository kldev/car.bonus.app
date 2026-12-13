using Calculations.Api.Common.Endpoints;

namespace Calculations.Api.Features.PayrollMonths;

internal sealed class PayrollMonthsEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/payroll-months").WithTags("Payroll months");
        GetPayrollMonths.Map(group);
        GetPayrollMonthLog.Map(group);
        ClosePayrollMonth.Map(group);
        ReopenPayrollMonth.Map(group);
    }
}
