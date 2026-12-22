namespace SafeIban.Core;

public enum IbanError
{
    Empty,
    UnsupportedCountry,
    InvalidLength,
    InvalidStructure,
    InvalidChecksum
}

public sealed record IbanResult
{
    public bool IsValid => Error is null;

    public IbanError? Error { get; init; }

    public string? Country { get; init; }

    /// <summary>The IBAN in groups of four, as it is printed on paper.</summary>
    public string? Formatted { get; init; }

    public string? BankCode { get; init; }

    public string? AccountNumber { get; init; }

    public Bank? Bank { get; init; }

    internal static IbanResult Invalid(IbanError error, string? country = null) =>
        new() { Error = error, Country = country };
}
