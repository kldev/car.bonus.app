-- Historia: kto, kiedy i dlaczego liczył, zamykał, otwierał (otwarcie zawsze z powodem).
CREATE TABLE hr.payroll_month_log (
    id          int IDENTITY(1, 1) NOT NULL CONSTRAINT pk_hr_payroll_month_log PRIMARY KEY,
    month_start date          NOT NULL CONSTRAINT fk_hr_payroll_month_log_month REFERENCES hr.payroll_month (month_start),
    action_code varchar(20)   NOT NULL CONSTRAINT ck_hr_payroll_month_log_action CHECK (action_code IN ('calculated', 'closed', 'reopened')),
    acted_at    datetime2(0)  NOT NULL CONSTRAINT df_hr_payroll_month_log_acted_at DEFAULT (sysutcdatetime()),
    acted_by    nvarchar(128) NOT NULL,
    detail      nvarchar(400) NULL
);

CREATE INDEX ix_hr_payroll_month_log_month ON hr.payroll_month_log (month_start, id);
