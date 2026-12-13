-- Przypisanie do projektu; daty włącznie, end_date NULL = bez końca.
-- Pracownik może mieć kilka przypisań naraz: dzień liczy się raz (DISTINCT robi Kotlin).
CREATE TABLE hr.assignments (
    id           int IDENTITY(1, 1) NOT NULL CONSTRAINT pk_hr_assignments PRIMARY KEY,
    employee_id  int                NOT NULL CONSTRAINT fk_hr_assignments_employee REFERENCES hr.employees (id),
    project_code varchar(20)        NOT NULL,
    start_date   date               NOT NULL,
    end_date     date               NULL,
    CONSTRAINT ck_hr_assignments_dates CHECK (end_date IS NULL OR end_date >= start_date)
);

-- przypisania pracownika zachodzące na miesiąc: start_date <= koniec miesiąca AND (end_date IS NULL OR end_date >= początek)
CREATE INDEX ix_hr_assignments_employee ON hr.assignments (employee_id, start_date) INCLUDE (end_date);
