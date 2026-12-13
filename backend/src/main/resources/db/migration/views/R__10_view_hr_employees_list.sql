-- Pracownicy do list wyboru we froncie.
CREATE OR ALTER VIEW hr.employees_list
AS
SELECT id, full_name
FROM hr.employees;
