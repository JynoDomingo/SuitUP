using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SuitUp.Models;

public class Suit
{
    public int SuitId { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Suit Name")]
    public string SuitName { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    [Range(1, 1000000, ErrorMessage = "Base price must be greater than zero.")]
    [Display(Name = "Base Price")]
    public decimal BasePrice { get; set; }

    [StringLength(260)]
    public string? ImagePath { get; set; }

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}
