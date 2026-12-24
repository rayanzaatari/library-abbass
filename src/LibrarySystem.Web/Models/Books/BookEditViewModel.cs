namespace LibrarySystem.Web.Models.Books;

// The edit page also sends back the version of the book it was opened with, so
// that saving can tell if someone else changed the book in the meantime.
public class BookEditViewModel : BookFormViewModel
{
    public byte[] RowVersion { get; set; } = [];
}
