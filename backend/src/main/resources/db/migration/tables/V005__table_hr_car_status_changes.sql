-- Stan auta: operator zapisuje tylko zmianę "od dnia X", bez daty końca. Okresy od - do liczy widok
-- hr.car_status_periods (LEAD). Przed pierwszą zmianą = brak auta (NONE) - reguła w Kotlinie.
-- Jedna zmiana na pracownika i dzień (klucz główny), więc okresy nie mogą się nakładać ani mieć dziur.
-- Zapis i usunięcie zmiany sięgającej zamkniętego miesiąca blokuje aplikacja (pod blokadą hr.payroll_month).
CREATE TABLE hr.car_status_changes (
    employee_id    int           NOT NULL CONSTRAINT fk_hr_car_status_changes_employee REFERENCES hr.employees (id),
    effective_from date          NOT NULL,
    car_code       varchar(20)   NOT NULL CONSTRAINT ck_hr_car_status_changes_code CHECK (car_code IN ('COMPANY_CAR', 'OWN_CAR', 'NONE')),
    plate_no       varchar(15)   NULL,
    recorded_at    datetime2(0)  NOT NULL CONSTRAINT df_hr_car_status_changes_recorded_at DEFAULT (sysutcdatetime()),
    recorded_by    nvarchar(128) NOT NULL,
    CONSTRAINT pk_hr_car_status_changes PRIMARY KEY (employee_id, effective_from),
    -- auto = numer rejestracyjny, brak auta = bez numeru
    CONSTRAINT ck_hr_car_status_changes_plate CHECK ((car_code = 'NONE' AND plate_no IS NULL)
                                                  OR (car_code <> 'NONE' AND plate_no IS NOT NULL))
);
