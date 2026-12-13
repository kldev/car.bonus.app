using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.CarBonus;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.CarBonus.Data;

/// <summary>A saved month result row (view hr.car_bonus_month_list) - same fields as CarBonusMonthItem in the Quarkus API.</summary>
public sealed record CarBonusMonthItem(
    YearMonth Month,
    int EmployeeId,
    string FullName,
    int ProjectDays,
    int OwnCarDays,
    int CompanyCarDays,
    int NoCarDays,
    decimal BonusEur,
    decimal DeductionEur,
    decimal TotalEur,
    DateTime CalculatedAt,
    string CalculatedBy,
    bool Closed
);

internal static class CarBonusMonthQueries
{
    extension(HrDbContext db)
    {
        /// <summary>The month's saved rows, ordered by employee (all employees or one).</summary>
        public async Task<IReadOnlyList<CarBonusMonthItem>> SavedMonthAsync(YearMonth month, int? employeeId, CancellationToken ct)
        {
            var start = month.FirstDay;
            var rows = db.CarBonusMonthList.AsNoTracking().Where(v => v.MonthStart == start);
            if (employeeId is { } id)
                rows = rows.Where(v => v.EmployeeId == id);
            var list = await rows.OrderBy(v => v.EmployeeId).ToListAsync(ct);
            return
            [
                .. list.Select(v => new CarBonusMonthItem(
                    YearMonth.From(v.MonthStart),
                    v.EmployeeId,
                    v.FullName,
                    v.ProjectDays,
                    v.OwnCarDays,
                    v.CompanyCarDays,
                    v.NoCarDays,
                    v.BonusEur,
                    v.DeductionEur,
                    v.TotalEur,
                    v.CalculatedAt,
                    v.CalculatedBy,
                    v.IsClosed
                )),
            ];
        }
    }
}

/// <summary>Input of the calculation: only what overlaps the month (like the conditions in hr.project_days).</summary>
internal static class CarBonusInputs
{
    extension(HrDbContext db)
    {
        public async Task<CarBonusInput> LoadCarBonusInputAsync(
            YearMonth month,
            int? employeeId,
            bool workingDaysOnly,
            CancellationToken ct
        )
        {
            var from = month.FirstDay;
            var to = month.LastDay;

            var calendar = await db
                .Calendar.AsNoTracking()
                .Where(c => c.DayDate >= from && c.DayDate <= to)
                .OrderBy(c => c.DayDate)
                .Select(c => new CalendarDay(c.DayDate, c.IsWorkingDay))
                .ToListAsync(ct);

            var assignmentRows = db.Assignments.AsNoTracking().Where(a => a.StartDate <= to && (a.EndDate == null || a.EndDate >= from));
            if (employeeId is { } id)
                assignmentRows = assignmentRows.Where(a => a.EmployeeId == id);
            var assignments = (await assignmentRows.ToListAsync(ct))
                .Select(a => new Assignment(a.EmployeeId, a.ProjectCode, a.StartDate, a.EndDate))
                .ToList();

            var employeeIds = assignments.Select(a => a.EmployeeId).Distinct().ToList();
            var periods =
                employeeIds.Count == 0
                    ? []
                    : (
                        await db
                            .CarStatusPeriods.AsNoTracking()
                            .Where(p => employeeIds.Contains(p.EmployeeId) && p.ValidFrom <= to && (p.ValidTo == null || p.ValidTo >= from))
                            .ToListAsync(ct)
                    )
                        .Select(p => new CarStatusPeriod(p.EmployeeId, p.CarCode, p.PlateNo, p.ValidFrom, p.ValidTo))
                        .ToList();

            var rates = (
                await db.CarRates.AsNoTracking().Where(r => r.ValidFrom <= to && (r.ValidTo == null || r.ValidTo >= from)).ToListAsync(ct)
            )
                .Select(r => new CarRate(r.RateCode, r.ValidFrom, r.ValidTo, r.AmountEur))
                .ToList();

            return new CarBonusInput(month, calendar, assignments, periods, rates, workingDaysOnly);
        }
    }
}
