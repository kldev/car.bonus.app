-- Przypisania z nazwą pracownika i projektu.
CREATE OR ALTER VIEW hr.assignments_list
AS
SELECT a.id, a.employee_id, e.full_name, a.project_code, p.name AS project_name, a.start_date, a.end_date
FROM hr.assignments AS a
JOIN hr.employees AS e ON e.id = a.employee_id
JOIN hr.projects AS p ON p.code = a.project_code;
