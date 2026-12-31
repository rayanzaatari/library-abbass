# Library System

## Purpose

A library system for three kinds of users, in English, Arabic (right to left) and French.

- **Borrower**: registers, searches the catalogue and sees only their own loans.
- **Librarian**: manages books, authors, categories and stock, lends and returns books, and sees overdue loans on the dashboard.
- **Admin**: does everything a librarian does, and also adds librarians, changes roles and deactivates accounts.

A borrower can have 3 books at a time, for 14 days each. Both limits are in `appsettings.json`, under `Loans`. Who can open each page is listed in [docs/authorization.md](docs/authorization.md).

## Screenshots

| English | العربية | Français |
| --- | --- | --- |
| ![The catalogue in English](docs/screenshots/books-en.png) | ![The catalogue in Arabic](docs/screenshots/books-ar.png) | ![The catalogue in French](docs/screenshots/books-fr.png) |
| ![The dashboard in English](docs/screenshots/dashboard-en.png) | ![The dashboard in Arabic](docs/screenshots/dashboard-ar.png) | ![The dashboard in French](docs/screenshots/dashboard-fr.png) |

## How to run

### Requirements

- .NET 10 SDK (`10.0.x`)
- SQL Server Express (`localhost\SQLEXPRESS`) and SSMS (optional, to look at the database)
- EF Core tool, restored from the repo with `dotnet tool restore`

### Steps

1. Clone the repo and go into the folder:

```powershell
git clone https://github.com/rayanzaatari/library-abbass.git
cd library-abbass
```

2. Check the connection string `LibraryDb` in `src/LibrarySystem.Web/appsettings.json`. Change the server name if your SQL Server isn't `localhost\SQLEXPRESS`.

3. Restore the tools and create the database:

```powershell
dotnet tool restore
dotnet ef database update --project src/LibrarySystem.Infrastructure --startup-project src/LibrarySystem.Web
```

4. Set the first staff accounts in user secrets (they are kept on your PC, never in the repo). The Admin is required: the app won't start until an Admin exists. The Librarian is optional:

```powershell
dotnet user-secrets set "Seed:Admin:Email" "admin@library.local" --project src/LibrarySystem.Web
dotnet user-secrets set "Seed:Admin:Password" "<a strong password>" --project src/LibrarySystem.Web
dotnet user-secrets set "Seed:Librarian:Email" "librarian@library.local" --project src/LibrarySystem.Web
dotnet user-secrets set "Seed:Librarian:Password" "<a strong password>" --project src/LibrarySystem.Web
```

On startup the app creates the roles (Admin, Librarian, Borrower) and these accounts if they don't exist yet. Passwords need at least 8 characters with an uppercase letter, a lowercase letter, a digit and a symbol. Anyone who registers on the site becomes a Borrower. The Admin can add more librarians, change roles and deactivate accounts on the Users page.

5. Optional: set a password for the demo borrowers, to start with example books and loans (see [Demo data](#demo-data)):

```powershell
dotnet user-secrets set "Seed:Demo:Password" "<a strong password>" --project src/LibrarySystem.Web
```

6. Run the app:

```powershell
dotnet run --project src/LibrarySystem.Web
```

Then open http://localhost:5096 and sign in with the Admin email and password from step 4.

7. Run the tests (they use a small database in memory, so SQL Server isn't needed):

```powershell
dotnet test
```

## Demo data

When `Seed:Demo:Password` is set and the database has no books, the app adds 22 books, 5 borrowers, 11 current loans (3 of them overdue) and 12 returned loans when it starts. It does this only in Development, and never changes a library that already has books.

The borrowers are `sara@library.local`, `karim@library.local`, `lea@library.local`, `omar@library.local` and `maya@library.local`. They all use the password you set.

To start again from an empty database, stop the app, run these two commands, then run the app again. **The first one deletes everything in the database:**

```powershell
dotnet ef database drop --project src/LibrarySystem.Infrastructure --startup-project src/LibrarySystem.Web
dotnet ef database update --project src/LibrarySystem.Infrastructure --startup-project src/LibrarySystem.Web
```

## Database

![Database diagram](docs/db-diagram.png)

## Project layers

- **LibrarySystem.Domain**: the entities (Book, Author, Category, Loan, StockMovement) and business rules. It depends on nothing else.
- **LibrarySystem.Application**: the services with the business rules (`AuthorService`, `CategoryService`, `BookService`, `LoanService`, `UserService`, `DashboardService`) and the repository interfaces they need. It contains no EF Core code.
- **LibrarySystem.Infrastructure**: database access with EF Core: `LibraryDbContext`, the repositories, the entity configurations and the migrations.
- **LibrarySystem.Web**: the ASP.NET Core MVC app (controllers, views, translations in `Resources`, `Program.cs`, `appsettings.json`). This is the startup project.
- **LibrarySystem.Tests**: the unit tests.
