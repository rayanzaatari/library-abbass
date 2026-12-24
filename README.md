Progress so far

\- Day 1: Set up the solution with Domain, Application, Infrastructure, Web and tests projects. Practised the Git workflow (branch, commit, push, pull request, merge).

\- Day 2: OOP practice (classes, inheritance, interfaces) in the practice folder. (PR #29)

\- Day 3: Added the domain entities and a DomainException for business rule errors. (PR #31)

\- Day 4: (PR #30)

\- Day 5: (work in progress)

\- Created a develop branch. All new work goes through pull requests into develop.

\- Clean-up: removed the template Class1.cs files and added this README. 



\# Library System



\## Purpose

A full library system with users and admins. Where it manages the library from stocks, book loaning, loan period, return period, authors and categories.. The librarian can lend a book to the client and put it in the system, or even check if there are more copies from the book..



\## How to run

\### Requirements

\- .NET 10 SDK (`10.0.x`)

\- SQL Server Express (`localhost\\SQLEXPRESS`) and SSMS (optional, to look at the database)

\- EF Core tool, restored from the repo with `dotnet tool restore`



\### Steps

1\. Clone the repo  and go into the folder:

git clone https://github.com/rayanzaatari/library-abbass.git

cd library-abbass



2\. Check the connection string `LibraryDb` in `src/LibrarySystem.Web/appsettings.json`. Change the server name if your SQL Server isn't `localhost\\SQLEXPRESS`.



3\. Restore the tools and create the database:

dotnet tool restore

dotnet ef database update --project src/LibrarySystem.Infrastructure --startup-project src/LibrarySystem.Web



4\. Set the first staff accounts in user secrets (they are kept on your PC, never in the repo). The Admin is required: the app won't start until an Admin exists. The Librarian is optional:

dotnet user-secrets set "Seed:Admin:Email" "admin@library.local" --project src/LibrarySystem.Web

dotnet user-secrets set "Seed:Admin:Password" "<a strong password>" --project src/LibrarySystem.Web

dotnet user-secrets set "Seed:Librarian:Email" "librarian@library.local" --project src/LibrarySystem.Web

dotnet user-secrets set "Seed:Librarian:Password" "<a strong password>" --project src/LibrarySystem.Web

On startup the app creates the roles (Admin, Librarian, Borrower) and these accounts if they don't exist yet. Passwords need at least 8 characters with an uppercase letter, a lowercase letter, a digit and a symbol. Anyone who registers on the site becomes a Borrower. The Admin can add more librarians, change roles and deactivate accounts on the Users page.



5\. Run the app:

dotnet run --project src/LibrarySystem.Web



Then open the URL shown in the terminal.

6\. Run the tests: dotnet test 







\## Project layers

\- \*\*LibrarySystem.Domain\*\*: the entities (Book, Author, Category, Loan, StockMovement) and business rules. It depends on nothing else.

- **LibrarySystem.Application**: the services with the business rules (`AuthorService`, `CategoryService`, `BookService`, `UserService`) and the repository interfaces they need. It contains no EF Core code.

\- \*\*LibrarySystem.Infrastructure\*\*: database access with EF Core: `LibraryDbContext`, the repositories, the entity configurations and the migrations.

\- \*\*LibrarySystem.Web\*\*: the ASP.NET Core MVC app (controllers, views, `Program.cs`, `appsettings.json`). This is the startup project.

\- \*\*LibrarySystem.Tests\*\*: the unit tests.

