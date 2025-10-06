-- Idempotent script to add a unique index on UserGroups(UserId, FilterGroupId)
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes i
    JOIN sys.objects o ON i.object_id = o.object_id
    WHERE o.name = 'UserGroups' AND i.name = 'UX_UserGroups_UserId_FilterGroupId'
)
BEGIN
    PRINT 'Creating unique index UX_UserGroups_UserId_FilterGroupId on dbo.UserGroups(UserId, FilterGroupId)';
    CREATE UNIQUE INDEX UX_UserGroups_UserId_FilterGroupId ON dbo.UserGroups(UserId, FilterGroupId);
END
ELSE
BEGIN
    PRINT 'Unique index UX_UserGroups_UserId_FilterGroupId already exists on dbo.UserGroups';
END
