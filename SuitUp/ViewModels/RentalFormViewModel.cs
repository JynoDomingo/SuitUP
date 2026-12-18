using System.ComponentModel.DataAnnotations;

namespace SuitUp.ViewModels;

public class RentalFormViewModel
{
    public int TransactionId { get; set; }
    public int SuitId { get; set; }
    public string SuitName { get; set; } = string.Empty;
    public string? SuitImagePath { get; set; }
    public decimal BasePrice { get; set; }

    [Required(ErrorMessage = "Please select a rental date range.")]
    [DataType(DataType.Date)]
    public DateTime? StartDate { get; set; }

    [Required(ErrorMessage = "Please select a rental date range.")]
    [DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }

    [Required(ErrorMessage = "Client name is required.")]
    [StringLength(100)]
    [Display(Name = "Client Name")]
    public string ClientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Contact number is required.")]
    [RegularExpression(@"^\d{11}$", ErrorMessage = "Contact number must be exactly 11 digits.")]
    [Display(Name = "Contact Number")]
    public string ContactDetails { get; set; } = string.Empty;

    [Display(Name = "Resizing service")]
    public bool Resizing { get; set; }

    [Range(0, 1000000, ErrorMessage = "Customization fee must be zero or more.")]
    [Display(Name = "Customization fee")]
    public decimal CustomizationFee { get; set; }

    [Display(Name = "Accessories")]
    public bool Accessories { get; set; }

    [Range(0, 10000000, ErrorMessage = "Down payment must be zero or more.")]
    [Display(Name = "Down payment")]
    public decimal DownPayment { get; set; }
}
