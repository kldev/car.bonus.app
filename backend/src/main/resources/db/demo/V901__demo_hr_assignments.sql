INSERT hr.assignments (employee_id, project_code, start_date, end_date) VALUES
    (1, 'PRJ-A', '20261001', NULL),          -- Anna: od października, bez końca
    (2, 'PRJ-B', '20261101', '20261120'),    -- Bartek: dwa projekty naraz od 10.11
    (2, 'PRJ-C', '20261110', NULL),
    (3, 'PRJ-B', '20261109', '20261113'),    -- Celina: jeden tydzień
    (4, 'PRJ-A', '20260901', '20261031');    -- Darek: skończył w październiku
