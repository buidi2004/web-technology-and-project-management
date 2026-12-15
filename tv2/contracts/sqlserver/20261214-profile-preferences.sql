-- Additive upgrade for M2 2.1. TV1 must include equivalent columns in the shared migration.
-- No rows, CV files or previous values are deleted. Safe to apply repeatedly.
IF COL_LENGTH(N'dbo.student_profiles', N'year_of_study_other') IS NULL
    ALTER TABLE dbo.student_profiles ADD year_of_study_other nvarchar(100) NULL;
IF COL_LENGTH(N'dbo.student_preferred_provinces', N'city_codes_json') IS NULL
    ALTER TABLE dbo.student_preferred_provinces ADD city_codes_json nvarchar(2000) NULL;
