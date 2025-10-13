-- Create AuditEntries table for audit logging
CREATE TABLE dbo.AuditEntries (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Timestamp DATETIMEOFFSET NOT NULL DEFAULT SYSUTCDATETIME(),
    UserId INT NULL,
    Username NVARCHAR(256) NULL,
    Action NVARCHAR(100) NOT NULL,
    Entity NVARCHAR(100) NULL,
    EntityId NVARCHAR(200) NULL,
    IpAddress NVARCHAR(100) NULL,
    UserAgent NVARCHAR(1024) NULL,
    Details NVARCHAR(MAX) NULL
);

-- Optional: index for querying by user and time
CREATE INDEX IX_AuditEntries_User_Timestamp ON dbo.AuditEntries (Username, Timestamp);
