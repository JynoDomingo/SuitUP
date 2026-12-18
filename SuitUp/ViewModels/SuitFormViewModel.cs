using System.ComponentModel.DataAnnotations;

namespace SuitUp.ViewModels;

public class SuitFormViewModel
{
    public int SuitId { get; set; }

    [Required(ErrorMessage = "Suit name is required.")]
    [StringLength(100)]
    [Display(Name = "Suit Name (color / style / design)")]
    public string SuitName { get; set; } = string.Empty;

    [Range(1, 1000000, ErrorMessage = "Base price must be between 1 and 1,000,000.")]
    [Display(Name = "Base Rental Price")]
    public decimal BasePrice { get; set; }

    [Display(Name = "Suit Image (JPG or PNG, max 2 MB)")]
    public IFormFile? ImageFile { get; set; }

    public string? ExistingImagePath { get; set; }
}
