namespace LibrarySystem.Domain.Constants;

// The three roles of the library system. Use these constants instead of
// typing "Admin" by hand, so a typo becomes a compile error, not a bug.
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Librarian = "Librarian";
    public const string Borrower = "Borrower";

    public static readonly string[] All = [Admin, Librarian, Borrower];
}
