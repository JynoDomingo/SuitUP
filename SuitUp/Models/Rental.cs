using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SuitUp.Models;

public static class ReservationStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Cancelled = "Cancelled";
}

public static class InventoryStates
{
    public const string Out = "Out";   // the suit is with the client
    public const string In = "In";     // the suit is back in the inventory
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

    // Letter size picked on the booking form: S, M, L or XL (XL covers XL-3XL+).
    [Required, StringLength(10)]
    public string Size { get; set; } = string.Empty;

    // Body measurements (cm) collected when the Fitting services option is chosen; inches are derived for display.
    [Column(TypeName = "decimal(6,1)")] public decimal? ChestCm { get; set; }
    [Column(TypeName = "decimal(6,1)")] public decimal? WaistCm { get; set; }
    [Column(TypeName = "decimal(6,1)")] public decimal? ShoulderCm { get; set; }

    [Column(TypeName = "decimal(18,2)")] public decimal ResizingFee { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal CustomizationFee { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal AccessoriesFee { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal TotalPrice { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal DownPayment { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal RemainingBalance { get; set; }

    [Required, StringLength(20)]
    public string ReservationStatus { get; set; } = ReservationStatuses.Pending;

    // Suit check-in / check-out. A confirmed rental is Out until the admin marks it In,
    // which is only allowed once RemainingBalance is 0 (see ReservationService.SetReturnedAsync).
    public bool IsReturned { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    [NotMapped]
    public bool IsCancelled => ReservationStatus == ReservationStatuses.Cancelled;

    [NotMapped]
    public string InventoryState => IsCancelled || IsReturned ? InventoryStates.In : InventoryStates.Out;

    [NotMapped]
    public decimal BasePriceAtBooking => TotalPrice - ResizingFee - CustomizationFee - AccessoriesFee;
}
