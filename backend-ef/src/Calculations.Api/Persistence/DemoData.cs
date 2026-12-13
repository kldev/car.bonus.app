using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Persistence;

/// <summary>
/// The article's demo data - the same rows as db/demo (V900-V903) in the Quarkus backend: Anna, Bartek, Celina, Darek,
/// projects PRJ-A..C, car changes and rates. Inserted only into an empty database, so a restart does not duplicate it.
/// </summary>
internal static class DemoData
{
    public static async Task SeedAsync(HrDbContext db, CancellationToken ct = default)
    {
        if (await db.Employees.AnyAsync(ct))
            return;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync(Sql, ct);
        await transaction.CommitAsync(ct);
    }

    private const string Sql = """
        MERGE hr.projects AS t
        USING (VALUES ('PRJ-A', N'Wdrożenie ERP'), ('PRJ-B', N'Migracja danych'), ('PRJ-C', N'Portal klienta')) AS s (code, name)
            ON t.code = s.code
        WHEN MATCHED THEN UPDATE SET name = s.name
        WHEN NOT MATCHED THEN INSERT (code, name, created_by) VALUES (s.code, s.name, N'demo');

        SET IDENTITY_INSERT hr.employees ON;
        INSERT hr.employees (id, full_name) VALUES (1, N'Anna'), (2, N'Bartek'), (3, N'Celina'), (4, N'Darek');
        SET IDENTITY_INSERT hr.employees OFF;

        INSERT hr.assignments (employee_id, project_code, start_date, end_date) VALUES
            (1, 'PRJ-A', '20261001', NULL),          -- Anna: from October, open-ended
            (2, 'PRJ-B', '20261101', '20261120'),    -- Bartek: two projects at once from Nov 10
            (2, 'PRJ-C', '20261110', NULL),
            (3, 'PRJ-B', '20261109', '20261113'),    -- Celina: one week
            (4, 'PRJ-A', '20260901', '20261031');    -- Darek: ended in October

        INSERT hr.car_status_changes (employee_id, effective_from, car_code, plate_no, recorded_by) VALUES
            (1, '20260101', 'OWN_CAR',     'WX 11111', N'demo'),
            (2, '20260101', 'OWN_CAR',     'KR 22222', N'demo'),
            (2, '20261116', 'COMPANY_CAR', 'WE 900AA', N'demo'),   -- Bartek: company car from Nov 16
            (4, '20260101', 'OWN_CAR',     'GD 44444', N'demo');

        INSERT hr.car_rates (rate_code, valid_from, valid_to, amount_eur) VALUES
            ('OWN_CAR',     '20260101', '20261130',  5.00),
            ('OWN_CAR',     '20261201', NULL,        6.00),   -- raise from December
            ('COMPANY_CAR', '20260101', NULL,       -3.00);
        """;
}
