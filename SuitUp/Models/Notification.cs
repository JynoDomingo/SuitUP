using System.ComponentModel.DataAnnotations;

namespace SuitUp.Models;

public class Notification
{
    public int NotificationId { get; set; }

    [Required]
    public string RecipientUserId { get; set; } = string.Empty;
    public ApplicationUser RecipientUser { get; set; } = null!;

    [Required, StringLength(500)]
    public string Message { get; set; } = string.Empty;

    public int RelatedTransactionId { get; set; }
    public Rental RelatedTransaction { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsRead { get; set; }
}
