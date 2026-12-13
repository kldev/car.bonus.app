-- Zmiany "od dnia", bez daty końca. Celina bez wpisów = bez auta.
INSERT hr.car_status_changes (employee_id, effective_from, car_code, plate_no, recorded_by) VALUES
    (1, '20260101', 'OWN_CAR',     'WX 11111', N'demo'),
    (2, '20260101', 'OWN_CAR',     'KR 22222', N'demo'),
    (2, '20261116', 'COMPANY_CAR', 'WE 900AA', N'demo'),   -- Bartek: od 16.11 firmowe
    (4, '20260101', 'OWN_CAR',     'GD 44444', N'demo');
