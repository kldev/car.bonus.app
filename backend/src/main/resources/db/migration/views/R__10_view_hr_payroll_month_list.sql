-- Miesiące rozliczeniowe: stan (otwarty / zamknięty), liczba pracowników i suma wyniku.
CREATE OR ALTER VIEW hr.payroll_month_list
AS
SELECT m.month_start, m.closed_at, m.closed_by,
       CAST(IIF(m.closed_at IS NULL, 0, 1) AS bit) AS is_closed,
       COUNT_BIG(b.employee_id)                    AS employee_count,
       ISNULL(SUM(b.total_eur), 0)                 AS total_eur
FROM hr.payroll_month AS m
LEFT JOIN hr.car_bonus_month AS b ON b.month_start = m.month_start
GROUP BY m.month_start, m.closed_at, m.closed_by;
