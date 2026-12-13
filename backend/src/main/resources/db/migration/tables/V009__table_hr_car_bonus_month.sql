-- Wynik: jeden wiersz na pracownika i miesiąc, liczony w Kotlinie i zapisywany od nowa
-- (usuń + wstaw w jednej transakcji) - ponowne przeliczenie daje ten sam wynik, bez duplikatów.
-- CHECK-i pilnują spójności sum, które wylicza aplikacja.
CREATE TABLE hr.car_bonus_month (
    month_start      date          NOT NULL CONSTRAINT fk_hr_car_bonus_month_month REFERENCES hr.payroll_month (month_start),
    employee_id      int           NOT NULL CONSTRAINT fk_hr_car_bonus_month_employee REFERENCES hr.employees (id),
    project_days     smallint      NOT NULL,
    own_car_days     smallint      NOT NULL,
    company_car_days smallint      NOT NULL,
    no_car_days      smallint      NOT NULL,
    bonus_eur        decimal(9,2)  NOT NULL,
    deduction_eur    decimal(9,2)  NOT NULL,      -- dodatnia liczba, odejmowana od bonusu
    total_eur        decimal(9,2)  NOT NULL,
    calculated_at    datetime2(0)  NOT NULL CONSTRAINT df_hr_car_bonus_month_calculated_at DEFAULT (sysutcdatetime()),
    calculated_by    nvarchar(128) NOT NULL,
    CONSTRAINT pk_hr_car_bonus_month PRIMARY KEY (month_start, employee_id),
    CONSTRAINT ck_hr_car_bonus_month_days CHECK (project_days = own_car_days + company_car_days + no_car_days
                                              AND own_car_days >= 0 AND company_car_days >= 0 AND no_car_days >= 0),
    CONSTRAINT ck_hr_car_bonus_month_amounts CHECK (bonus_eur >= 0 AND deduction_eur >= 0
                                                 AND total_eur = bonus_eur - deduction_eur)
);

CREATE INDEX ix_hr_car_bonus_month_employee ON hr.car_bonus_month (employee_id, month_start);
