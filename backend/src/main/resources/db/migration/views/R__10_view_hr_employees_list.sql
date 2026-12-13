-- Pracownicy: lista do zarządzania i do list wyboru, z liczbą przypisań (aktywne = trwają dziś albo później).
CREATE OR ALTER VIEW hr.employees_list
AS
SELECT e.id, e.full_name,
       COUNT(a.id) AS assignment_count,
       COUNT(CASE WHEN a.end_date IS NULL OR a.end_date >= CAST(sysutcdatetime() AS date) THEN a.id END) AS active_assignment_count
FROM hr.employees AS e
LEFT JOIN hr.assignments AS a ON a.employee_id = e.id
GROUP BY e.id, e.full_name;
