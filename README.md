# UniRead

UniRead is an ASP.NET Core MVC campus textbook marketplace with listings, messaging, and an admin analytics dashboard.

## Run locally

Install the .NET 8 SDK and SQL Server LocalDB on Windows. Open `UniRead.sln` in Visual Studio or run the following from the repository root.

```powershell
dotnet run --project UniRead
```

Startup creates the local UniReadDb database and stored procedures. Uploaded images, local accounts, and listings are excluded from the repository.

## Set up a local administrator

Register your own Gmail address in the app and complete the development verification flow. In your local UniReadDb database, replace the placeholder below with that account's email and run the query. Sign out and back in to load the admin role.

```sql
UPDATE dbo.Users SET IsAdmin = 1
WHERE SchoolEmail = N'your-address@gmail.com' AND IsVerified = 1;
```

Development mode also supports an optional, untracked `UniRead/Database/Admin.local.sql` script. It runs on each development startup against the master connection, so select UniReadDb explicitly and make the script safe to repeat.

## Development settings

Email delivery is simulated. The app logs verification links and enables `DevAutoVerify` for local testing. Configure real delivery, remove verification-link logging, and disable automatic verification before deploying publicly.
