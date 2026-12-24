using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibrarySystem.Web.Models.Users;

public class ChangeRoleViewModel
{
    [Required(ErrorMessage = "Validation_Required")]
    [Display(Name = "Field_Role")]
    public string Role { get; set; } = string.Empty;

    // Only for showing the page. The form doesn't post these back.
    [ValidateNever]
    public string FullName { get; set; } = string.Empty;
    [ValidateNever]
    public IReadOnlyList<SelectListItem> Roles { get; set; } = [];
}
