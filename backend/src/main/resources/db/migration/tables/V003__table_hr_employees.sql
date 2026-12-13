CREATE TABLE hr.employees (
    id        int IDENTITY(1, 1) NOT NULL CONSTRAINT pk_hr_employees PRIMARY KEY,
    full_name nvarchar(200)      NOT NULL
);
