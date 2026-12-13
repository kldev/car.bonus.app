-- Wynik miesiąca z nazwiskiem i stanem miesiąca - lista dla API. Nic nie liczy od nowa.
CREATE OR ALTER VIEW hr.car_bonus_month_list
AS
SELECT b.month_start, b.employee_id, e.full_name,
       b.project_days, b.own_car_days, b.company_car_days, b.no_car_days,
       b.bonus_eur, b.deduction_eur, b.total_eur,
       b.calculated_at, b.calculated_by,
       CAST(IIF(m.closed_at IS NULL, 0, 1) AS bit) AS is_closed
FROM hr.car_bonus_month AS b
JOIN hr.employees AS e ON e.id = b.employee_id
JOIN hr.payroll_month AS m ON m.month_start = b.month_start;
