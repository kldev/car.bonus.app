-- Okresy stanu auta wyliczone ze zmian "od dnia": koniec = dzień przed następną zmianą pracownika,
-- ostatni okres bez końca (valid_to NULL). Wejście wyliczenia w Kotlinie; dzień przed pierwszym okresem = NONE.
CREATE OR ALTER VIEW hr.car_status_periods
AS
SELECT employee_id, car_code, plate_no,
       effective_from AS valid_from,
       DATEADD(day, -1, LEAD(effective_from) OVER (PARTITION BY employee_id ORDER BY effective_from)) AS valid_to
FROM hr.car_status_changes;
