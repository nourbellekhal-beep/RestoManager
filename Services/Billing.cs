namespace RestoManager.Services;

public sealed class Bill
{
    public decimal SubTotal { get; init; }
    public decimal Discount { get; init; }
    public decimal TaxRate { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal Total { get; init; }
    public string? PromoCode { get; init; }
}

public static class Billing
{
    public static decimal Round(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static Bill Calculate(decimal subTotal, decimal discount, decimal vatRate, string? promoCode)
    {
        if (subTotal < 0)
            subTotal = 0;

        if (discount < 0)
            discount = 0;

        if (discount > subTotal)
            discount = subTotal;

        var taxable = Round(subTotal - discount);
        var tax = Round(taxable * vatRate);

        return new Bill
        {
            SubTotal = Round(subTotal),
            Discount = Round(discount),
            TaxRate = vatRate,
            TaxAmount = tax,
            Total = Round(taxable + tax),
            PromoCode = string.IsNullOrWhiteSpace(promoCode) ? null : promoCode.Trim().ToUpperInvariant()
        };
    }
}
