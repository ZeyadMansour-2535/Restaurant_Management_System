# Restaurant Management System

**Live demo (browser):** https://zeyadmansour-2535.github.io/Restaurant_Management_System/ - an interactive re-creation of this app's screens and flows with sample data, for anyone who cannot run the Windows app.

A Windows Forms restaurant POS for .NET 10 and SQL Server. The app uses the existing `Restaurant_DB` database and does not create, drop, or migrate tables automatically.

## Requirements

- Windows 10/11
- .NET 10 SDK
- SQL Server instance `ZEYAD`, reachable using Windows Authentication
- Existing database `Restaurant_DB` with the `Users`, `MenuItems`, `Tables`, `Customers`, `Orders`, and `OrderDetails` tables
- The Windows account running the app must have the necessary database permissions

The connection string is configured in `Data/DbConnectionFactory.cs`:

```text
Server=ZEYAD;Database=Restaurant_DB;Integrated Security=True;TrustServerCertificate=True;
```

## Build and run

From this directory in PowerShell:

```powershell
dotnet restore
dotnet build
dotnet test .\RestaurantManagementSystem.Tests\RestaurantManagementSystem.Tests.csproj
dotnet run
```

You can also double-click `run.bat`, or in VS Code choose **Terminal → Run Task → Run Restaurant Management System**. The launcher checks the standard .NET install and then the user-local install.

Build the application after each implementation phase; move to the next phase only when the build succeeds.

To check connectivity and read the existing menu/table counts without changing data:

```powershell
dotnet run -- --verify-database
```

The application targets `net10.0-windows`; it cannot run on non-Windows systems.

## First administrator and sign-in

- If `Users` is empty, the sign-in screen offers first-administrator setup. Choose a username and a password of at least 12 characters. The password is stored as a PBKDF2-SHA256 hash.
- If users already exist, sign in with an account whose `PasswordHash` uses the application's PBKDF2 format. Existing records are preserved; the application does not reset or rewrite accounts.
- Passwords stored in an unknown or legacy format are not accepted. Have a database administrator provision or migrate those accounts securely before sign-in.
- Administrators can access orders, menu, table, and customer management. Cashiers can access the dashboard and orders.
- Use the language toggle to switch the interface between English and Arabic/RTL.

## Features

- Dashboard counts for today's orders and sales, pending/completed orders, table availability, and recent orders
- PBKDF2 password verification and a first-admin setup guarded by an exclusive database lock
- Menu item search, category filtering, add/edit/availability controls, and safe deletion checks
- Table/customer management, search, customer order history, and protection for records referenced by orders
- Dine-in/takeaway order creation, customer/table selection, multi-item cart, editable quantities, totals, and receipt preview/printing
- Transactional order save/update, preserved historical unit prices, pending-order completion/cancellation, and table occupancy updates
- Parameterized SQL commands and generic user-facing database error messages
- Automated tests for password hashing and input validation

## Database safety

The application uses the existing schema and performs no automatic schema changes. It never drops/recreates tables or deletes existing data during setup. Menu items, customers, and tables with order references cannot be deleted through the UI.

There is no SQL migration file because the inspected schema already contains the columns required by the application.
