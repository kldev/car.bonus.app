using Calculations.Domain.Payroll;

namespace Calculations.Domain.Tests.Payroll;

public sealed class PayrollMonthTests
{
    private static readonly YearMonth November = new(2026, 11);
    private static readonly DateTimeOffset At = new(2026, 12, 13, 7, 2, 12, TimeSpan.Zero);

    private static PayrollMonth Closed()
    {
        var month = PayrollMonth.Open(November);
        month.Close("ksiegowosc", At).Ok();
        return month;
    }

    [Fact]
    public void Calculating_a_closed_month_is_refused()
    {
        var e = Closed().EnsureOpenForCalculation().Failure().Is<Conflict>();
        Assert.Equal("payroll_month.closed", e.Problems.Single().Code);
    }

    [Fact]
    public void Closing_twice_is_refused()
    {
        var e = Closed().Close("ksiegowosc", At).Failure().Is<Conflict>();
        Assert.Equal("payroll_month.already_closed", e.Problems.Single().Code);
    }

    [Fact]
    public void Closing_a_month_never_calculated_is_refused()
    {
        var e = PayrollMonth.RequireCalculated(new YearMonth(2027, 1), existing: null).Failure().Is<Conflict>();
        Assert.Equal("payroll_month.not_calculated", e.Problems.Single().Code);
    }

    [Fact]
    public void Reopening_without_a_reason_is_refused()
    {
        var e = Closed().Reopen("bo tak").Failure().Is<InvalidData>();
        Assert.Equal("payroll_month.reopen_reason_required", e.Problems.Single().Code);
    }

    [Fact]
    public void Reopening_an_open_month_is_refused()
    {
        var e = PayrollMonth.Open(November).Reopen("Korekta: auto firmowe od 23.11").Failure().Is<Conflict>();
        Assert.Equal("payroll_month.not_closed", e.Problems.Single().Code);
    }

    [Fact]
    public void Close_reopen_with_a_reason_and_calculate_again()
    {
        var month = Closed();
        Assert.True(month.IsClosed);

        var reason = month.Reopen("  Korekta: auto firmowe Bartka wydane 23.11, nie 16.11 ").Ok();

        Assert.Equal("Korekta: auto firmowe Bartka wydane 23.11, nie 16.11", reason);
        Assert.False(month.IsClosed);
        month.EnsureOpenForCalculation().Ok();
    }
}
