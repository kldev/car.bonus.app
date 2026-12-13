-- Projekty z danych demo. MERGE, bo w dev (out-of-order) V013 mógł je już założyć z nazwą = kod.
MERGE hr.projects AS t
USING (VALUES ('PRJ-A', N'Wdrożenie ERP'), ('PRJ-B', N'Migracja danych'), ('PRJ-C', N'Portal klienta')) AS s (code, name)
    ON t.code = s.code
WHEN MATCHED THEN UPDATE SET name = s.name
WHEN NOT MATCHED THEN INSERT (code, name, created_by) VALUES (s.code, s.name, N'demo');
