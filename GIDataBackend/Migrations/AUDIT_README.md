Audit logging implementation

What changed
- Added `Models/AuditEntry.cs` and registered DbSet in `Data/GIDataContext.cs`.
- Added `Services/IAuditService.cs` and `Services/AuditService.cs`.
- Registered `IAuditService` in `Program.cs`.
- Added audit recording calls in `AuthController`, `MediaController`, `GIDataController`, and `AdminUsersController` for common actions (login, logout, view/list/download media, view/create/update/delete reports, create/delete users).
- Created SQL script `Migrations/Create_AuditEntries_Table.sql` you can run to add the table to your database.
- Frontend: updated `App.jsx` to POST to `/api/auth/logout` when logging out so the backend records the logout event.

Applying the database changes

Option A - Run the SQL directly (recommended for production environments with manual deployments):
1. Open SQL Server Management Studio (SSMS) and connect to your GIData database.
2. Run the script file `Migrations/Create_AuditEntries_Table.sql`.

Option B - Use Entity Framework Migrations (if you use EF migrations):
1. In the project folder, add a migration:
   dotnet ef migrations add AddAuditEntriesTable
2. Update the database:
   dotnet ef database update

Notes: the project currently configures `GIDataContext` and will include the `AuditEntries` DbSet. Using EF migrations will scaffold the same table.

Sample queries

- Recent audits:
  SELECT TOP(100) * FROM dbo.AuditEntries ORDER BY Timestamp DESC;

- Actions by user:
  SELECT * FROM dbo.AuditEntries WHERE Username = 'alice' ORDER BY Timestamp DESC;

- Downloads of PDFs in last 7 days:
  SELECT * FROM dbo.AuditEntries WHERE Entity = 'PDF' AND Action = 'ViewMedia' AND Timestamp >= SYSUTCDATETIME() - 7 ORDER BY Timestamp DESC;

Security and privacy

Audit records may include usernames, IP addresses, user agent strings, and free-form details. Ensure your database and backups are secured and retention policies are defined according to your organization's rules.

Next steps
- (Optional) Add an admin UI to view recent audit events (use paging and filters). A simple API endpoint can be added to return recent `AuditEntries`.
- (Optional) Add server-side rate limiting or sampling for very frequent events, or compress repetitive events.
- (Optional) Add a background task to archive old audit rows into a cheaper table/DB.

If you'd like, I can now:
- Add an `AuditController` with paginated endpoints for the frontend admin UI.
- Add a small React component inside `AdminPanel.jsx` to show latest audit events and filtering.

*** End of README
