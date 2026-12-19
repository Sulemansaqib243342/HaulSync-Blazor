# HaulSync (Blazor Server + ADO.NET + SQL Server)

## Run it in 4 steps
1. **Install**: .NET 8 SDK, SQL Server (Express/Developer) and SQL Server Management Studio (SSMS).
2. **Create the database**: open SSMS, connect, open `Database/01_create_haulsyncdb.sql`, press **F5**.
3. **Check the connection string** in `appsettings.json` (default: `Server=localhost;Database=HaulSyncDb;Trusted_Connection=True;`).
   For SQL Express use `Server=.\SQLEXPRESS;...`
4. In this folder run `dotnet run`, open the printed https://localhost:xxxx address.
   On the first start the app inserts the demo data (see `Data/DbSeeder.cs`).

Demo logins (code is always 123456): `driver@demo.haulsync.de`, `vendor@demo.haulsync.de`, `dispatch@haulsync.de`.
To reset the demo data: delete all rows (or re-run the SQL script) and restart the app.

## Folder map
- `Database/` SQL script for SSMS
- `Data/` ADO.NET: `Db.cs` (connection helper), `Store.cs` (all SQL), `DbSeeder.cs` (demo data)
- `Models/` one C# class per table
- `Services/` business rules: matching, agreements, accounts, OTP, e-mail
- `Components/` Razor UI: `Layout/`, `Shared/` (reusable pieces), `Pages/` (screens)
- `wwwroot/app.css` the original stylesheet (pulse and floating effects removed)
