using System.ComponentModel.DataAnnotations;

namespace LibrarySystem.Web.Models.Books;

// Opening stock is only asked for when a book is created. The edit page doesn't
// have it, because later changes to the stock must be recorded as movements.
public class BookCreateViewModel : BookFormViewModel
{
    [Required(ErrorMessage = "Validation_Required")]
    [Range(0, 10000, ErrorMessage = "Validation_Range")]
    [Display(Name = "Field_OpeningStock")]
    public int? OpeningStock { get; set; }
}
