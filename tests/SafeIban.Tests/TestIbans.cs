using System.Numerics;

namespace SafeIban.Tests;

internal static class TestIbans
{
    /// <summary>Builds a Turkish IBAN with correct check digits for a made-up account.</summary>
    public static string Turkish(string bankCode, string account = "0000000000000001")
    {
        var bban = $"{bankCode}0{account}";
        // T = 29 and R = 27, followed by two zeros in place of the check digits.
        var remainder = (int)(BigInteger.Parse(bban + "292700") % 97);

        return $"TR{98 - remainder:00}{bban}";
    }
}
