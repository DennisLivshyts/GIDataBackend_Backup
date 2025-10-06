-- SQL script to create tables for filter groups and criteria
-- Run this on your MSSQL database where the application connects

CREATE TABLE dbo.FilterGroups (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Description NVARCHAR(500) NULL,
    IsLocked BIT NOT NULL DEFAULT 0,
    GroupType INT NOT NULL DEFAULT 0 -- 0=All,1=Pedi,2=NonPedi
);

CREATE TABLE dbo.FilterCriteria (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    FilterGroupId INT NOT NULL,
    [Column] NVARCHAR(100) NOT NULL,
    [Operator] NVARCHAR(50) NOT NULL,
    [Value] NVARCHAR(MAX) NOT NULL,
    CONSTRAINT FK_FilterCriteria_FilterGroups FOREIGN KEY (FilterGroupId) REFERENCES dbo.FilterGroups(Id) ON DELETE CASCADE
);

CREATE TABLE dbo.UserGroups (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    FilterGroupId INT NOT NULL,
    CONSTRAINT FK_UserGroups_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE,
    CONSTRAINT FK_UserGroups_FilterGroups FOREIGN KEY (FilterGroupId) REFERENCES dbo.FilterGroups(Id) ON DELETE CASCADE
);

-- Indexes to speed up lookups
CREATE INDEX IX_FilterCriteria_FilterGroupId ON dbo.FilterCriteria(FilterGroupId);
CREATE INDEX IX_UserGroups_UserId ON dbo.UserGroups(UserId);
CREATE INDEX IX_UserGroups_FilterGroupId ON dbo.UserGroups(FilterGroupId);

-- Example: Seed a group for Facility A and B
INSERT INTO dbo.FilterGroups (Name, Description, IsLocked) VALUES ('Facility A and B', 'Reports for facility A or B', 1);
DECLARE @gid INT = SCOPE_IDENTITY();
INSERT INTO dbo.FilterCriteria (FilterGroupId, [Column], [Operator], [Value]) VALUES (@gid, 'Facility', 'In', 'FacilityA,FacilityB');

GO
