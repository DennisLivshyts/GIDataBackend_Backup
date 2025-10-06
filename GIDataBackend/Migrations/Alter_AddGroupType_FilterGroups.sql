/*
 Idempotent ALTER script to add GroupType to FilterGroups.
 - Adds GroupType INT NOT NULL with default 0 if the column does not exist
 - Adds a default constraint DF_FilterGroups_GroupType
 - Heuristically maps existing group names to GroupType values:
     1 => Pedi
     2 => NonPedi
     0 => All (default)
 Run this on your development/production database when you're ready.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE Name = N'GroupType' AND Object_ID = OBJECT_ID(N'dbo.FilterGroups')
)
BEGIN
    PRINT 'Adding GroupType column to dbo.FilterGroups...';
    ALTER TABLE dbo.FilterGroups ADD GroupType INT NOT NULL CONSTRAINT DF_FilterGroups_GroupType DEFAULT(0);

    PRINT 'Mapping existing group names to GroupType (heuristic)...';
    UPDATE dbo.FilterGroups
    SET GroupType =
      CASE
        WHEN LOWER(Name) LIKE '%pedi%' OR LOWER(Name) LIKE '%pediatric%' OR LOWER(Name) LIKE '%pulmonary%' THEN 1
        WHEN LOWER(Name) LIKE '%gi%' OR LOWER(Name) LIKE '%gastro%' OR LOWER(Name) LIKE '%nonpedi%' THEN 2
        ELSE 0
      END;

    PRINT 'GroupType column added and values migrated.';
END
ELSE
BEGIN
    PRINT 'GroupType column already exists on dbo.FilterGroups. No changes made.';
END

COMMIT TRANSACTION;

GO
