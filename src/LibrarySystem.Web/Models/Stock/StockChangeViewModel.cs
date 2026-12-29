using System.ComponentModel.DataAnnotations;
using LibrarySystem.Domain.Entities;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibrarySystem.Web.Models.Stock;

public class StockChangeViewModel
{
    [Required(ErrorMessage = "Validation_Required")]
    [Range(1, 10000, ErrorMessage = "Validation_Range")]
    [Display(Name = "Field_Quantity")]
    public int? Quantity { get; set; }

    [Required(ErrorMessage = "Validation_Required")]
    [Display(Name = "Field_Reason")]
    public StockMovementReason? Reason { get; set; }

    [ValidateNever]
    public string BookTitle { get; set; } = string.Empty;

    [ValidateNever]
    public int AvailableCopies { get; set; }

    [ValidateNever]
    public int TotalCopies { get; set; }

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Reasons { get; set; } = [];
}
