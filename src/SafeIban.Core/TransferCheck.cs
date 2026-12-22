namespace SafeIban.Core;

public enum TransferKind
{
    SameBank,
    Domestic,
    International
}

/// <param name="Kind">Null when either IBAN is invalid.</param>
/// <param name="FastAvailable">Both institutions take part in FAST. Amount limits are not checked.</param>
public sealed record TransferCheck(IbanResult Source, IbanResult Destination, TransferKind? Kind, bool FastAvailable)
{
    public static TransferCheck Create(string? source, string? destination)
    {
        var from = IbanValidator.Validate(source);
        var to = IbanValidator.Validate(destination);

        if (!from.IsValid || !to.IsValid)
        {
            return new TransferCheck(from, to, null, false);
        }

        if (from.Country != "TR" || to.Country != "TR")
        {
            return new TransferCheck(from, to, TransferKind.International, false);
        }

        if (from.BankCode == to.BankCode)
        {
            return new TransferCheck(from, to, TransferKind.SameBank, false);
        }

        var fast = from.Bank is { Fast: true } && to.Bank is { Fast: true };
        return new TransferCheck(from, to, TransferKind.Domestic, fast);
    }
}
