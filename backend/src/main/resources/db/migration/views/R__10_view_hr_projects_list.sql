-- Projekty z liczbą przypisanych osób (wszystkich i aktywnych: przypisanie trwa dziś albo później).
CREATE OR ALTER VIEW hr.projects_list
AS
SELECT p.code, p.name, p.created_at, p.created_by,
       COUNT(DISTINCT a.employee_id) AS employee_count,
       COUNT(DISTINCT CASE WHEN a.end_date IS NULL OR a.end_date >= CAST(sysutcdatetime() AS date) THEN a.employee_id END) AS active_employee_count
FROM hr.projects AS p
LEFT JOIN hr.assignments AS a ON a.project_code = p.code
GROUP BY p.code, p.name, p.created_at, p.created_by;
