namespace SafeIban.Core;

public static class IbanValidator
{
    private const int HeaderLength = 4;

    private static readonly Dictionary<string, BbanFormat> Formats =
        EmbeddedJson.Read<Dictionary<string, string>>("countries.json")
            .ToDictionary(entry => entry.Key, entry => BbanFormat.Parse(entry.Value));

    public static IReadOnlyCollection<string> SupportedCountries => Formats.Keys;

    public static IbanResult Validate(string? input)
    {
        var iban = Normalize(input);

        if (iban.Length == 0)
        {
            return IbanResult.Invalid(IbanError.Empty);
        }

        if (iban.Length < HeaderLength || !Formats.TryGetValue(iban[..2], out var format))
        {
            return IbanResult.Invalid(IbanError.UnsupportedCountry);
        }

        var country = iban[..2];

        if (iban.Length != HeaderLength + format.Length)
        {
            return IbanResult.Invalid(IbanError.InvalidLength, country);
        }

        if (!char.IsAsciiDigit(iban[2]) || !char.IsAsciiDigit(iban[3]) || !format.Matches(iban.AsSpan(HeaderLength)))
        {
            return IbanResult.Invalid(IbanError.InvalidStructure, country);
        }

        if (!HasValidChecksum(iban))
        {
            return IbanResult.Invalid(IbanError.InvalidChecksum, country);
        }

        var result = new IbanResult
        {
            Country = country,
            Formatted = string.Join(' ', iban.Chunk(4).Select(group => new string(group)))
        };

        return country == "TR" ? WithTurkishDetails(result, iban) : result;
    }

    // TR + 2 check digits + 5-digit bank code + 1 reserved digit + 16-character account number
    private static IbanResult WithTurkishDetails(IbanResult result, string iban)
    {
        var bankCode = iban.Substring(4, 5);

        return result with
        {
            BankCode = bankCode,
            AccountNumber = iban[10..],
            Bank = BankDirectory.Find(bankCode)
        };
    }

    private static string Normalize(string? input) =>
        string.Concat((input ?? string.Empty).Where(c => !char.IsWhiteSpace(c) && c != '-')).ToUpperInvariant();

    // ISO 7064 MOD 97-10: the first four characters go to the end and A-Z count as 10-35.
    private static bool HasValidChecksum(string iban)
    {
        var remainder = 0;

        for (var i = 0; i < iban.Length; i++)
        {
            var c = iban[(i + HeaderLength) % iban.Length];

            remainder = char.IsAsciiDigit(c)
                ? (remainder * 10 + (c - '0')) % 97
                : (remainder * 100 + (c - 'A' + 10)) % 97;
        }

        return remainder == 1;
    }
}
