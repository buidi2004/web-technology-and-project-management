-- Additive M2 2.2 owner-only labels. Include equivalent columns in TV1's shared migration.
IF COL_LENGTH(N'dbo.student_cvs', N'display_name') IS NULL
    ALTER TABLE dbo.student_cvs ADD display_name nvarchar(100) NULL;
IF COL_LENGTH(N'dbo.student_cvs', N'private_note') IS NULL
    ALTER TABLE dbo.student_cvs ADD private_note nvarchar(1000) NULL;
