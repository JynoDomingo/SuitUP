namespace SuitUp.Services;

public record RentalPricing(
    decimal ResizingFee,
    decimal CustomizationFee,
    decimal AccessoriesFee,
    decimal TotalPrice,
    decimal DownPayment,
    decimal RemainingBalance);

public interface IPricingService
{
    decimal CalculateTotal(decimal basePrice, bool resizing, decimal customizationFee, bool accessories);
    RentalPricing Calculate(decimal basePrice, bool resizing, decimal customizationFee, bool accessories, decimal downPayment);
    decimal MinimumDownPayment(decimal totalPrice);
}

public class PricingService : IPricingService
{
    public const decimal ResizingCharge = 200m;
    public const decimal AccessoriesCharge = 400m;
    public const decimal MinimumDownPaymentRatio = 0.5m;

    /// <summary>The down payment can never be less than half of the total price (rounded up to the centavo).</summary>
    public decimal MinimumDownPayment(decimal totalPrice)
        => Math.Round(totalPrice * MinimumDownPaymentRatio, 2, MidpointRounding.AwayFromZero);

    public decimal CalculateTotal(decimal basePrice, bool resizing, decimal customizationFee, bool accessories)
    {
        if (basePrice < 0) throw new ArgumentOutOfRangeException(nameof(basePrice), "Base price cannot be negative.");
        if (customizationFee < 0) throw new ArgumentOutOfRangeException(nameof(customizationFee), "Customization fee cannot be negative.");

        return basePrice
             + (resizing ? ResizingCharge : 0m)
             + customizationFee
             + (accessories ? AccessoriesCharge : 0m);
    }

    public RentalPricing Calculate(decimal basePrice, bool resizing, decimal customizationFee, bool accessories, decimal downPayment)
    {
        var total = CalculateTotal(basePrice, resizing, customizationFee, accessories);

        if (downPayment < MinimumDownPayment(total) || downPayment > total)
            throw new ArgumentOutOfRangeException(nameof(downPayment), "Down payment must be between half of the total price and the total price.");

        return new RentalPricing(
            resizing ? ResizingCharge : 0m,
            customizationFee,
            accessories ? AccessoriesCharge : 0m,
            total,
            downPayment,
            total - downPayment);
    }
}
