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
}

public class PricingService : IPricingService
{
    public const decimal ResizingCharge = 200m;
    public const decimal AccessoriesCharge = 400m;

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

        if (downPayment < 0 || downPayment > total)
            throw new ArgumentOutOfRangeException(nameof(downPayment), "Down payment must be between 0 and the total price.");

        return new RentalPricing(
            resizing ? ResizingCharge : 0m,
            customizationFee,
            accessories ? AccessoriesCharge : 0m,
            total,
            downPayment,
            total - downPayment);
    }
}
