# Permission table

Who can open each page and send each form. [How it was tested](#how-it-was-tested) is at the end.

- **Yes**: the page opens, or the form reaches its action, which then checks the values.
- **Sign in**: the visitor is sent to the sign-in page.
- **No**: the user is sent to the Access denied page, even when they type the URL.

## Pages (GET)

| Page | URL | Visitor | Borrower | Librarian | Admin |
| --- | --- | --- | --- | --- | --- |
| Home | `/` | Yes | Yes | Yes | Yes |
| Privacy | `/Home/Privacy` | Yes | Yes | Yes | Yes |
| Error page | `/Home/Error` | Yes | Yes | Yes | Yes |
| Page not found | `/Home/Status/404` | Yes | Yes | Yes | Yes |
| Register | `/Account/Register` | Yes | Yes | Yes | Yes |
| Sign in | `/Account/Login` | Yes | Yes | Yes | Yes |
| Access denied | `/Account/AccessDenied` | Yes | Yes | Yes | Yes |
| Catalogue and search | `/Books` | Sign in | Yes | Yes | Yes |
| Book details | `/Books/Details/{id}` | Sign in | Yes | Yes | Yes |
| Create a book | `/Books/Create` | Sign in | No | Yes | Yes |
| Edit a book | `/Books/Edit/{id}` | Sign in | No | Yes | Yes |
| Add copies | `/Stock/Add/{id}` | Sign in | No | Yes | Yes |
| Remove copies | `/Stock/Remove/{id}` | Sign in | No | Yes | Yes |
| Authors | `/Authors` | Sign in | No | Yes | Yes |
| Create, edit, delete an author | `/Authors/Create`, `/Authors/Edit/{id}`, `/Authors/Delete/{id}` | Sign in | No | Yes | Yes |
| Categories | `/Categories` | Sign in | No | Yes | Yes |
| Create, edit, delete a category | `/Categories/Create`, `/Categories/Edit/{id}`, `/Categories/Delete/{id}` | Sign in | No | Yes | Yes |
| Dashboard | `/Dashboard` | Sign in | No | Yes | Yes |
| Current and overdue loans | `/Loans`, `/Loans?overdueOnly=true` | Sign in | No | Yes | Yes |
| Issue a loan | `/Loans/Create` | Sign in | No | Yes | Yes |
| My loans | `/MyLoans` | Sign in | Yes | No | No |
| Users | `/Users` | Sign in | No | No | Yes |
| Create a librarian | `/Users/Create` | Sign in | No | No | Yes |
| Change a role | `/Users/ChangeRole/{id}` | Sign in | No | No | Yes |
| Deactivate a user | `/Users/Deactivate/{id}` | Sign in | No | No | Yes |

The stock history on the book details page is shown only to a Librarian or an Admin. My loans shows only the loans of the signed-in borrower.

## Forms (POST)

Every form below was sent twice: once with its antiforgery token and once without. Without the token, the app never accepted it: anyone allowed to use the form got error 400.

| Form | URL | Visitor | Borrower | Librarian | Admin |
| --- | --- | --- | --- | --- | --- |
| Change the language | `/Language/SetLanguage` | Yes | Yes | Yes | Yes |
| Register | `/Account/Register` | Yes | Yes | Yes | Yes |
| Sign in | `/Account/Login` | Yes | Yes | Yes | Yes |
| Sign out | `/Account/Logout` | Sign in | Yes | Yes | Yes |
| Create, edit a book | `/Books/Create`, `/Books/Edit/{id}` | Sign in | No | Yes | Yes |
| Add, remove copies | `/Stock/Add/{id}`, `/Stock/Remove/{id}` | Sign in | No | Yes | Yes |
| Create, edit, delete an author | `/Authors/Create`, `/Authors/Edit/{id}`, `/Authors/Delete/{id}` | Sign in | No | Yes | Yes |
| Create, edit, delete a category | `/Categories/Create`, `/Categories/Edit/{id}`, `/Categories/Delete/{id}` | Sign in | No | Yes | Yes |
| Issue a loan | `/Loans/Create` | Sign in | No | Yes | Yes |
| Return a loan | `/Loans/Return/{id}` | Sign in | No | Yes | Yes |
| Create a librarian | `/Users/Create` | Sign in | No | No | Yes |
| Change a role | `/Users/ChangeRole/{id}` | Sign in | No | No | Yes |
| Deactivate, activate a user | `/Users/Deactivate/{id}`, `/Users/Activate/{id}` | Sign in | No | No | Yes |

## How it was tested

On 30 December 2026 a script sent every request in the two tables to the app, running on SQL Server with a new database, and compared each answer with the table. All of them matched.

| Who | Account | What the script saw |
| --- | --- | --- |
| Visitor | none, not signed in | Public pages opened. Every other page redirected to `/Account/Login`. |
| Borrower | a new account made on the Register page | The catalogue and My loans opened. Staff and admin pages redirected to `/Account/AccessDenied`. |
| Librarian | the librarian account created at start-up from the settings | The dashboard, books, stock, authors, categories and loans opened. Users and My loans redirected to `/Account/AccessDenied`. |
| Admin | the admin account created at start-up from the settings | Everything opened except My loans, which redirected to `/Account/AccessDenied`. |

- The pages were opened for a real book, author, category and user.
- The forms were sent empty, or for an id that does not exist, so that nothing was changed. This tests who can reach a form, not what the form does.
- Sign out was sent last, once per role. After it, `/Books` redirected to `/Account/Login`.

## How it is kept correct

`AuthorizationRulesTests` fails if:

- a new action has neither `[Authorize]` nor `[AllowAnonymous]`, or another page becomes public;
- the roles change on Users (Admin), on Dashboard, Loans, Stock, Authors or Categories (Admin and Librarian), or on My loans (Borrower);
- creating or editing a book is opened to anyone other than an Admin or a Librarian;
- a POST has no `[ValidateAntiForgeryToken]`.
