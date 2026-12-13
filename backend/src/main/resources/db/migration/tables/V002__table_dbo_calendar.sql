-- Kalendarz: dni wolne i święta w jednym miejscu zamiast liczenia dnia tygodnia w kodzie.
-- Aplikacja (Kotlin) rozwija okresy na dni przez ten kalendarz; brak dnia w kalendarzu = błąd konfiguracji.
CREATE TABLE dbo.calendar (
    day_date       date          NOT NULL CONSTRAINT pk_calendar PRIMARY KEY,
    is_working_day bit           NOT NULL,
    holiday_name   nvarchar(100) NULL
);
