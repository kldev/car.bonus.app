-- Szczegóły: każdy policzony dzień, zapisywany w tej samej transakcji co suma (odpowiedź na reklamację
-- "czemu tyle" bez przeliczania). Usunięcie sumy pracownika usuwa jego dni (ON DELETE CASCADE),
-- więc nie zostaną dni bez sumy ani suma z dniami z poprzedniego liczenia.
CREATE TABLE hr.car_bonus_day (
    month_start date         NOT NULL,
    employee_id int          NOT NULL,
    day_date    date         NOT NULL,
    car_code    varchar(20)  NOT NULL CONSTRAINT ck_hr_car_bonus_day_code CHECK (car_code IN ('OWN_CAR', 'COMPANY_CAR', 'NONE')),
    amount_eur  decimal(9,2) NOT NULL,
    CONSTRAINT pk_hr_car_bonus_day PRIMARY KEY (month_start, employee_id, day_date),
    CONSTRAINT fk_hr_car_bonus_day_month FOREIGN KEY (month_start, employee_id)
        REFERENCES hr.car_bonus_month (month_start, employee_id) ON DELETE CASCADE,
    CONSTRAINT ck_hr_car_bonus_day_in_month CHECK (day_date >= month_start AND day_date <= EOMONTH(month_start)),
    CONSTRAINT ck_hr_car_bonus_day_none_zero CHECK (car_code <> 'NONE' OR amount_eur = 0)
);
