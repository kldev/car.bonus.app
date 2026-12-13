-- Historia miesiąca rozliczeniowego dla API: kto, kiedy i dlaczego liczył, zamykał, otwierał.
CREATE OR ALTER VIEW hr.payroll_month_log_list
AS
SELECT id, month_start, action_code, acted_at, acted_by, detail
FROM hr.payroll_month_log;
