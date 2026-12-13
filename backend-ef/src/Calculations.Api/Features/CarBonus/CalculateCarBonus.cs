using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.CarBonus.Data;
using Calculations.Api.Persistence;
using Calculations.Api.Persistence.Entities;
using Calculations.Domain;
using Calculations.Domain.CarBonus;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.CarBonus;

/// <summary>
/// POST /api/car-bonus/{month}/calculate?employeeId&amp;workingDaysOnly - calculates and saves the month (or one employee)
/// and returns the saved rows. One transaction (TransactionBehavior), like the Quarkus handler:
/// 1. lock the payroll month row (or create it) and refuse a closed month (409),
/// 2. calculate in the domain - a missing calendar day or rate refuses (422) and nothing is saved,
/// 3. delete the previous result (the month or the employee; days go by ON DELETE CASCADE) and insert the new one,
/// 4. write the log. The lock comes before reading the input: a car status change or a close waits for the end.
/// </summary>
public static class CalculateCarBonus
{
    public sealed record Command(YearMonth Month, int? EmployeeId, bool WorkingDaysOnly)
        : ICommand<Result<IReadOnlyList<CarBonusMonthItem>>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapPost(ApiEndpoints.CarBonus.Calculate, Endpoint).WithName("Calculate car bonus").WithSummary("Calculate and save a month");

    private static async Task<Results<Ok<IReadOnlyList<CarBonusMonthItem>>, ProblemResult>> Endpoint(
        string month,
        int? employeeId,
        bool? workingDaysOnly,
        ISender sender,
        CancellationToken ct
    )
    {
        if (!RouteValues.Month(month).TryGet(out var parsed, out var failure))
            return new ProblemResult(failure);
        return (await sender.Send(new Command(parsed, employeeId, workingDaysOnly ?? true), ct)).ToOk();
    }

    public sealed class Handler(HrDbContext db, PayrollMonthStore months, CurrentPerson person, TimeProvider clock)
        : ICommandHandler<Command, Result<IReadOnlyList<CarBonusMonthItem>>>
    {
        public async ValueTask<Result<IReadOnlyList<CarBonusMonthItem>>> Handle(Command command, CancellationToken cancellationToken)
        {
            var row = await months.LockAsync(command.Month, cancellationToken)
                ?? await months.CreateAsync(command.Month, cancellationToken);
            if (!PayrollMonthStore.ToDomain(row).EnsureOpenForCalculation().TryGet(out _, out var closed))
                return closed;

            var input = await db.LoadCarBonusInputAsync(command.Month, command.EmployeeId, command.WorkingDaysOnly, cancellationToken);
            if (!CarBonusCalculator.Calculate(input).TryGet(out var result, out var missing))
                return missing;

            await ReplaceAsync(result, command.EmployeeId, cancellationToken);
            var detail = $"pracowników: {result.Employees.Count}" + (command.EmployeeId is { } id ? $", tylko employee_id = {id}" : "");
            months.Log(command.Month, PayrollMonthActions.Calculated, detail);
            await db.SaveChangesAsync(cancellationToken);

            // a list is typed as an interface and C# has no implicit conversion from one, hence the union constructor
            return new Result<IReadOnlyList<CarBonusMonthItem>>(
                await db.SavedMonthAsync(command.Month, command.EmployeeId, cancellationToken)
            );
        }

        private async Task ReplaceAsync(CarBonusResult result, int? employeeId, CancellationToken cancellationToken)
        {
            var start = result.Month.FirstDay;
            var previous = db.CarBonusMonths.Where(m => m.MonthStart == start);
            if (employeeId is { } id)
                previous = previous.Where(m => m.EmployeeId == id);
            await previous.ExecuteDeleteAsync(cancellationToken);

            var calculatedAt = clock.UtcNowToSecond();
            foreach (var employee in result.Employees)
            {
                db.CarBonusMonths.Add(
                    new CarBonusMonthEntity
                    {
                        MonthStart = start,
                        EmployeeId = employee.EmployeeId,
                        ProjectDays = (short)employee.ProjectDays,
                        OwnCarDays = (short)employee.OwnCarDays,
                        CompanyCarDays = (short)employee.CompanyCarDays,
                        NoCarDays = (short)employee.NoCarDays,
                        BonusEur = employee.BonusEur,
                        DeductionEur = employee.DeductionEur,
                        TotalEur = employee.TotalEur,
                        CalculatedAt = calculatedAt,
                        CalculatedBy = person.Login,
                    }
                );
                db.CarBonusDays.AddRange(
                    employee.Days.Select(d => new CarBonusDayEntity
                    {
                        MonthStart = start,
                        EmployeeId = employee.EmployeeId,
                        DayDate = d.Date,
                        CarCode = d.CarCode,
                        AmountEur = d.AmountEur,
                    })
                );
            }
        }
    }
}
