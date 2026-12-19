using System.ComponentModel.DataAnnotations;

namespace SuitUp.ViewModels;

public class RentalFormViewModel : IValidatableObject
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

    [Display(Name = "Fitting services")]
    public bool Resizing { get; set; }

    [Range(0, 1000000, ErrorMessage = "Customization fee must be zero or more.")]
    [Display(Name = "Customization fee")]
    public decimal CustomizationFee { get; set; }

    [Display(Name = "Accessories")]
    public bool Accessories { get; set; }

    // Letter size picked with the size buttons on the booking form.
    [Required(ErrorMessage = "Please select a size.")]
    [RegularExpression("^(S|M|L|XL)$", ErrorMessage = "Please select a valid size.")]
    [Display(Name = "Size")]
    public string? Size { get; set; }

    // Body measurements in cm. Required only when Fitting services is ticked (see Validate below).
    // The inches boxes on the form are a browser-side helper only and are never posted.
    [Range(typeof(decimal), "60", "200", ErrorMessage = "Chest must be between 60 and 200 cm (about 23.6 - 78.7 in).")]
    [Display(Name = "Chest")]
    public decimal? ChestCm { get; set; }

    [Range(typeof(decimal), "50", "200", ErrorMessage = "Waist must be between 50 and 200 cm (about 19.7 - 78.7 in).")]
    [Display(Name = "Waist")]
    public decimal? WaistCm { get; set; }

    [Range(typeof(decimal), "30", "80", ErrorMessage = "Shoulder must be between 30 and 80 cm (about 11.8 - 31.5 in).")]
    [Display(Name = "Shoulder")]
    public decimal? ShoulderCm { get; set; }

    [Range(0, 10000000, ErrorMessage = "Down payment must be zero or more.")]
    [Display(Name = "Down payment")]
    public decimal DownPayment { get; set; }

    // "History" when the admin opened the edit form from the Suit History dashboard.
    public string? ReturnTo { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Resizing) yield break;

        if (ChestCm is null)
            yield return new ValidationResult("Please enter your chest measurement.", new[] { nameof(ChestCm) });
        if (WaistCm is null)
            yield return new ValidationResult("Please enter your waist measurement.", new[] { nameof(WaistCm) });
        if (ShoulderCm is null)
            yield return new ValidationResult("Please enter your shoulder measurement.", new[] { nameof(ShoulderCm) });
    }
}
