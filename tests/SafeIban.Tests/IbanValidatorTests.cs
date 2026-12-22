using System.Globalization;
using SafeIban.Core;

namespace SafeIban.Tests;

public class IbanValidatorTests
{
    // Examples from the SWIFT IBAN registry.
    [Theory]
    [InlineData("TR330006100519786457841326")]
    [InlineData("DE89370400440532013000")]
    [InlineData("GB29NWBK60161331926819")]
    [InlineData("FR1420041010050500013M02606")]
    [InlineData("NL91ABNA0417164300")]
    [InlineData("NO9386011117947")]
    [InlineData("MT84MALT011000012345MTLCAST001S")]
    public void Accepts_registry_examples(string iban)
    {
        var result = IbanValidator.Validate(iban);

        Assert.True(result.IsValid);
        Assert.Equal(iban[..2], result.Country);
    }

    [Theory]
    [InlineData(null, IbanError.Empty)]
    [InlineData("  ", IbanError.Empty)]
    [InlineData("TR", IbanError.UnsupportedCountry)]
    [InlineData("US330006100519786457841326", IbanError.UnsupportedCountry)]
    [InlineData("TR33000610051978645784132", IbanError.InvalidLength)]
    [InlineData("TR3300061005197864578413266", IbanError.InvalidLength)]
    [InlineData("TRX30006100519786457841326", IbanError.InvalidStructure)]
    [InlineData("TR33A006100519786457841326", IbanError.InvalidStructure)]
    [InlineData("TR330006100519786457841327", IbanError.InvalidChecksum)]
    [InlineData("TR330006100519786457843126", IbanError.InvalidChecksum)]
    public void Reports_why_an_iban_is_invalid(string? iban, IbanError expected)
    {
        var result = IbanValidator.Validate(iban);

        Assert.False(result.IsValid);
        Assert.Equal(expected, result.Error);
    }

    [Theory]
    [InlineData("TR33 0006 1005 1978 6457 8413 26")]
    [InlineData("tr33-0006-1005-1978-6457-8413-26")]
    public void Ignores_separators_and_case(string iban)
    {
        Assert.Equal("TR33 0006 1005 1978 6457 8413 26", IbanValidator.Validate(iban).Formatted);
    }

    [Fact]
    public void Lowercase_i_is_not_affected_by_the_turkish_culture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

        try
        {
            Assert.True(IbanValidator.Validate("it60x0542811101000000123456").IsValid);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Resolves_the_bank_and_account_of_a_turkish_iban()
    {
        var result = IbanValidator.Validate(TestIbans.Turkish("00064", "0001234567890123"));

        Assert.Equal("00064", result.BankCode);
        Assert.Equal("İş Bankası", result.Bank?.Name);
        Assert.Equal("0001234567890123", result.AccountNumber);
    }

    [Fact]
    public void Unknown_bank_code_does_not_make_an_iban_invalid()
    {
        var result = IbanValidator.Validate(TestIbans.Turkish("00999"));

        Assert.True(result.IsValid);
        Assert.Null(result.Bank);
    }

    [Fact]
    public void Bank_codes_are_five_digits()
    {
        Assert.All(BankDirectory.All, bank => Assert.Matches("^[0-9]{5}$", bank.Code));
    }
}
