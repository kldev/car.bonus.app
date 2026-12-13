-- Przypisanie wskazuje istniejący projekt. Kody użyte już w przypisaniach dostają projekt o nazwie = kod
-- (do poprawienia w aplikacji), żeby klucz obcy dało się założyć na istniejących danych.
INSERT hr.projects (code, name, created_by)
SELECT DISTINCT a.project_code, a.project_code, N'flyway'
FROM hr.assignments AS a
WHERE NOT EXISTS (SELECT 1 FROM hr.projects AS p WHERE p.code = a.project_code);

ALTER TABLE hr.assignments
    ADD CONSTRAINT fk_hr_assignments_project FOREIGN KEY (project_code) REFERENCES hr.projects (code);

-- ludzie na projekcie i sprawdzenie "projekt w użyciu" przed usunięciem
CREATE INDEX ix_hr_assignments_project ON hr.assignments (project_code, start_date) INCLUDE (employee_id, end_date);
