-- Stawki z okresem obowiązywania (daty włącznie, valid_to NULL = bez końca): zmiana stawki = nowy wiersz.
-- Kwota dnia ze stawki obowiązującej TEGO dnia; brak stawki = błąd w Kotlinie, nie zero.
-- Nienakładanie się okresów tego samego kodu sprawdza aplikacja przy zapisie stawki.
CREATE TABLE hr.car_rates (
    rate_code  varchar(20)  NOT NULL CONSTRAINT ck_hr_car_rates_code CHECK (rate_code IN ('OWN_CAR', 'COMPANY_CAR')),
    valid_from date         NOT NULL,
    valid_to   date         NULL,
    amount_eur decimal(9,2) NOT NULL,           -- dodatnia = bonus, ujemna = potrącenie
    CONSTRAINT pk_hr_car_rates PRIMARY KEY (rate_code, valid_from),
    CONSTRAINT ck_hr_car_rates_dates CHECK (valid_to IS NULL OR valid_to >= valid_from)
);
