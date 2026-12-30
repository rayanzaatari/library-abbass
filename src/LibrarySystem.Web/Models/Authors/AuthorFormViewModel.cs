using System.ComponentModel.DataAnnotations;

namespace LibrarySystem.Web.Models.Authors;

// Used by the create and edit pages.
public class AuthorFormViewModel
{
    [Required(ErrorMessage = "Validation_Required")]
    [StringLength(200, ErrorMessage = "Validation_StringLength")]
    [Display(Name = "Field_Name")]
    public string Name { get; set; } = string.Empty;
}
