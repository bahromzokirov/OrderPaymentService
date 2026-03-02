using System.Text.RegularExpressions;

namespace OrderPaymentService.Shared.Kernel;

public sealed partial record Money : ValueObject
{
    private decimal Amount { get; }
    private string Currency { get; }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency.ToUpperInvariant();
    }

    public static Result<Money> Create(decimal amount, string currency)
    {
        if (amount < 0)
            return Result.Failure<Money>(Error.Validation("Money.NegativeAmount", "Amount cannot be negative"));

        if (string.IsNullOrWhiteSpace(currency))
            return Result.Failure<Money>(Error.Validation("Money.EmptyCurrency", "Currency is required"));

        if (!CurrencyRegex().IsMatch(currency))
            return Result.Failure<Money>(Error.Validation("Money.InvalidCurrency", "Currency must be a 3-letter ISO code"));

        return new Money(amount, currency);
    }

    public static Money Zero(string currency) => new(0, currency);

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString() => $"{Amount} {Currency}";

    [GeneratedRegex("^[A-Za-z]{3}$")]
    private static partial Regex CurrencyRegex();
}

