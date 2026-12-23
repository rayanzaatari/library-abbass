using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibrarySystem.Web.Models.Books;

// The fields shared by the create and edit pages.
public class BookFormViewModel
{
    [Required(ErrorMessage = "Validation_Required")]
    [StringLength(20, ErrorMessage = "Validation_StringLength")]
    [RegularExpression(@"\s*[0-9][0-9Xx\- ]*", ErrorMessage = "Validation_Isbn")]
    [Display(Name = "Field_Isbn")]
    public string Isbn { get; set; } = string.Empty;

    [Required(ErrorMessage = "Validation_Required")]
    [StringLength(200, ErrorMessage = "Validation_StringLength")]
    [Display(Name = "Field_Title")]
    public string Title { get; set; } = string.Empty;

    // int? and not int: an empty choice becomes null, so [Required] can catch it.
    [Required(ErrorMessage = "Validation_Required")]
    [Display(Name = "Field_Author")]
    public int? AuthorId { get; set; }

    [Required(ErrorMessage = "Validation_Required")]
    [Display(Name = "Field_Category")]
    public int? CategoryId { get; set; }

    // The choices in the two dropdowns. The controller fills them; the form doesn't post them.
    [ValidateNever]
    public IReadOnlyList<SelectListItem> Authors { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Categories { get; set; } = [];
}
