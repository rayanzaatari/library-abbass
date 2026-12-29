using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibrarySystem.Web.Models.Loans;

public class LoanCreateViewModel
{
    [Required(ErrorMessage = "Validation_Required")]
    [Display(Name = "Field_Borrower")]
    public string? BorrowerId { get; set; }

    [Required(ErrorMessage = "Validation_Required")]
    [Display(Name = "Field_Book")]
    public int? BookId { get; set; }

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Borrowers { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Books { get; set; } = [];
}
