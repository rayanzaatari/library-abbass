using System.ComponentModel.DataAnnotations;

namespace LibrarySystem.Web.Models.Categories;

// Used by the create and edit pages.
public class CategoryFormViewModel
{
    [Required(ErrorMessage = "Validation_Required")]
    [StringLength(100, ErrorMessage = "Validation_StringLength")]
    [Display(Name = "Field_Name")]
    public string Name { get; set; } = string.Empty;
}
