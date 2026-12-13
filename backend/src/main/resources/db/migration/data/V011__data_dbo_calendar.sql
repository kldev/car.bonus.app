-- Kalendarz 2020-2035 z polskimi świętami ustawowymi.
-- Dzień tygodnia od 1900-01-01 (poniedziałek): % 7 = 0 pon ... 5 sob, 6 nd - niezależne od SET DATEFIRST i języka.
-- Liczby 0..9999 z iloczynu VALUES zamiast GENERATE_SERIES (działa też przy poziomie zgodności < 160).
WITH digits AS (SELECT n FROM (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS v(n)),
     numbers AS (SELECT a.n + 10 * b.n + 100 * c.n + 1000 * d.n AS n
                 FROM digits AS a CROSS JOIN digits AS b CROSS JOIN digits AS c CROSS JOIN digits AS d)
INSERT dbo.calendar (day_date, is_working_day)
SELECT x.day_date, IIF(DATEDIFF(day, '19000101', x.day_date) % 7 < 5, 1, 0)
FROM numbers
CROSS APPLY (SELECT DATEADD(day, numbers.n, CAST('20200101' AS date)) AS day_date) AS x
WHERE x.day_date <= '20351231';

-- Wielkanoc (algorytm Meeusa/Jonesa/Butchera) - od niej Poniedziałek Wielkanocny, Zielone Świątki i Boże Ciało.
WITH years AS (SELECT DISTINCT YEAR(day_date) AS y FROM dbo.calendar),
     easter AS (
        SELECT y, DATEFROMPARTS(y, (h + l - 7 * m + 114) / 31, (h + l - 7 * m + 114) % 31 + 1) AS easter_sunday
        FROM years
        CROSS APPLY (SELECT y % 19 AS a, y / 100 AS b, y % 100 AS c) AS s1
        CROSS APPLY (SELECT b / 4 AS d, b % 4 AS e, (b + 8) / 25 AS f, c / 4 AS i, c % 4 AS k) AS s2
        CROSS APPLY (SELECT (b - f + 1) / 3 AS g) AS s3
        CROSS APPLY (SELECT (19 * a + b - d - g + 15) % 30 AS h) AS s4
        CROSS APPLY (SELECT (32 + 2 * e + 2 * i - h - k) % 7 AS l) AS s5
        CROSS APPLY (SELECT (a + 11 * h + 22 * l) / 451 AS m) AS s6
     ),
     holidays AS (
        SELECT DATEFROMPARTS(y.y, f.m, f.d) AS day_date, f.name
        FROM years AS y
        CROSS JOIN (VALUES (1, 1, N'Nowy Rok'), (1, 6, N'Trzech Króli'), (5, 1, N'Święto Pracy'),
                           (5, 3, N'Święto Konstytucji 3 Maja'), (8, 15, N'Wniebowzięcie NMP'),
                           (11, 1, N'Wszystkich Świętych'), (11, 11, N'Święto Niepodległości'),
                           (12, 25, N'Boże Narodzenie'), (12, 26, N'Drugi dzień Bożego Narodzenia')) AS f(m, d, name)
        UNION ALL
        SELECT DATEFROMPARTS(y, 12, 24), N'Wigilia' FROM years WHERE y >= 2025   -- dzień wolny od 2025
        UNION ALL
        SELECT easter_sunday, N'Wielkanoc' FROM easter
        UNION ALL
        SELECT DATEADD(day, 1, easter_sunday), N'Poniedziałek Wielkanocny' FROM easter
        UNION ALL
        SELECT DATEADD(day, 49, easter_sunday), N'Zielone Świątki' FROM easter
        UNION ALL
        SELECT DATEADD(day, 60, easter_sunday), N'Boże Ciało' FROM easter
     )
UPDATE c
SET is_working_day = 0, holiday_name = h.name
FROM dbo.calendar AS c
JOIN holidays AS h ON h.day_date = c.day_date;
