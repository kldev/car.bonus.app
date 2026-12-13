-- Projekty, do których przypisuje się pracowników. Kod nadaje człowiek (np. PRJ-A): wielkie litery, cyfry, myślnik.
CREATE TABLE hr.projects (
    code       varchar(20)   NOT NULL CONSTRAINT pk_hr_projects PRIMARY KEY,
    name       nvarchar(200) NOT NULL,
    created_at datetime2(0)  NOT NULL CONSTRAINT df_hr_projects_created_at DEFAULT sysutcdatetime(),
    created_by nvarchar(128) NOT NULL,
    CONSTRAINT ck_hr_projects_code CHECK (len(code) >= 2 AND code COLLATE Latin1_General_BIN2 NOT LIKE '%[^A-Z0-9-]%'),
    CONSTRAINT ck_hr_projects_name CHECK (len(name) > 0)
);
