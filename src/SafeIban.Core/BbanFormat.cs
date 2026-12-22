namespace SafeIban.Core;

/// <summary>
/// The national part of an IBAN, written as in the SWIFT registry: "6n16c" means
/// six digits followed by sixteen letters or digits.
/// </summary>
internal sealed class BbanFormat
{
    private readonly string _classes;

    private BbanFormat(string classes) => _classes = classes;

    public int Length => _classes.Length;

    public static BbanFormat Parse(string specification)
    {
        var classes = string.Empty;
        var count = 0;

        foreach (var c in specification)
        {
            if (char.IsAsciiDigit(c))
            {
                count = count * 10 + (c - '0');
            }
            else
            {
                classes += new string(c, count);
                count = 0;
            }
        }

        return new BbanFormat(classes);
    }

    public bool Matches(ReadOnlySpan<char> bban)
    {
        if (bban.Length != _classes.Length)
        {
            return false;
        }

        for (var i = 0; i < bban.Length; i++)
        {
            var matches = _classes[i] switch
            {
                'n' => char.IsAsciiDigit(bban[i]),
                'a' => char.IsAsciiLetterUpper(bban[i]),
                _ => char.IsAsciiDigit(bban[i]) || char.IsAsciiLetterUpper(bban[i])
            };

            if (!matches)
            {
                return false;
            }
        }

        return true;
    }
}
