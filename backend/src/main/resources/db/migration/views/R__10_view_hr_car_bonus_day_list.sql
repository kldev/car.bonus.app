-- Zapisane dni z nazwą święta i dniem roboczym z kalendarza - reklamacja "czemu tyle" bez przeliczania.
CREATE OR ALTER VIEW hr.car_bonus_day_list
AS
SELECT d.month_start, d.employee_id, d.day_date, c.is_working_day, c.holiday_name, d.car_code, d.amount_eur
FROM hr.car_bonus_day AS d
JOIN dbo.calendar AS c ON c.day_date = d.day_date;
