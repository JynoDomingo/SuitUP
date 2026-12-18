using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SuitUp.Models;

public static class ReservationStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
}

public class Rental
{
    [Key]
    public int TransactionId { get; set; }

    public int SuitId { get; set; }
    public Suit Suit { get; set; } = null!;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [Required, StringLength(100)]
    public string ClientName { get; set; } = string.Empty;

    [Required, StringLength(11)]
    [RegularExpression(@"^\d{11}$", ErrorMessage = "Contact number must be exactly 11 digits.")]
    public string ContactDetails { get; set; } = string.Empty;

    [Column(TypeName = "date")]
    public DateTime StartDate { get; set; }

    [Column(TypeName = "date")]
    public DateTime EndDate { get; set; }

    [Column(TypeName = "decimal(18,2)")] public decimal ResizingFee { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal CustomizationFee { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal AccessoriesFee { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal TotalPrice { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal DownPayment { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal RemainingBalance { get; set; }

    [Required, StringLength(20)]
    public string ReservationStatus { get; set; } = ReservationStatuses.Pending;

    [NotMapped]
    public decimal BasePriceAtBooking => TotalPrice - ResizingFee - CustomizationFee - AccessoriesFee;
}
