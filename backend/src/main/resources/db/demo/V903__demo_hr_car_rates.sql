INSERT hr.car_rates (rate_code, valid_from, valid_to, amount_eur) VALUES
    ('OWN_CAR',     '20260101', '20261130',  5.00),
    ('OWN_CAR',     '20261201', NULL,        6.00),   -- podwyżka od grudnia
    ('COMPANY_CAR', '20260101', NULL,       -3.00);
