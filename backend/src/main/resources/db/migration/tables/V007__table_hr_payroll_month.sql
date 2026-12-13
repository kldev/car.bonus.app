-- Stan miesiąca rozliczeniowego: wiersz powstaje przy pierwszym liczeniu, closed_at NOT NULL = zamknięty.
-- Aplikacja blokuje ten wiersz (UPDLOCK, HOLDLOCK / PESSIMISTIC_WRITE) przy zapisie wyniku, zamknięciu,
-- otwarciu i zmianie stanu auta - zamknięcie nie przejdzie w połowie zapisu.
CREATE TABLE hr.payroll_month (
    month_start date          NOT NULL CONSTRAINT pk_hr_payroll_month PRIMARY KEY,
    closed_at   datetime2(0)  NULL,
    closed_by   nvarchar(128) NULL,
    CONSTRAINT ck_hr_payroll_month_first_day CHECK (DAY(month_start) = 1),
    CONSTRAINT ck_hr_payroll_month_closed CHECK ((closed_at IS NULL AND closed_by IS NULL)
                                              OR (closed_at IS NOT NULL AND closed_by IS NOT NULL))
);
