namespace SuitUp.Services;

public static class MeasurementConverter
{
    public const decimal CmPerInch = 2.54m;

    public static decimal CmToInches(decimal cm) => Math.Round(cm / CmPerInch, 1, MidpointRounding.AwayFromZero);

    public static decimal InchesToCm(decimal inches) => Math.Round(inches * CmPerInch, 1, MidpointRounding.AwayFromZero);
}
