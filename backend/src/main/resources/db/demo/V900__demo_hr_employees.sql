-- Dane demo z artykułu (tylko profile dev i test: quarkus.flyway.locations z db/demo).
SET IDENTITY_INSERT hr.employees ON;
INSERT hr.employees (id, full_name) VALUES (1, N'Anna'), (2, N'Bartek'), (3, N'Celina'), (4, N'Darek');
SET IDENTITY_INSERT hr.employees OFF;
