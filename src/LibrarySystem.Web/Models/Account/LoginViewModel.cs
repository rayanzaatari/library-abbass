using System.ComponentModel.DataAnnotations;

namespace LibrarySystem.Web.Models.Account;

public class LoginViewModel
{
    [Required(ErrorMessage = "Validation_Required")]
    [EmailAddress(ErrorMessage = "Validation_Email")]
    [Display(Name = "Field_Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Validation_Required")]
    [DataType(DataType.Password)]
    [Display(Name = "Field_Password")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Field_RememberMe")]
    public bool RememberMe { get; set; }
}
