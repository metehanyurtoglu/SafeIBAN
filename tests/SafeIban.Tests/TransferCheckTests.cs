using SafeIban.Core;

namespace SafeIban.Tests;

public class TransferCheckTests
{
    private const string GermanIban = "DE89370400440532013000";

    [Theory]
    [InlineData("00064", "00064", TransferKind.SameBank, false)]
    [InlineData("00064", "00829", TransferKind.Domestic, true)]
    [InlineData("00064", "00001", TransferKind.Domestic, false)]
    [InlineData("00064", "00999", TransferKind.Domestic, false)]
    public void Compares_the_two_banks(string source, string destination, TransferKind kind, bool fast)
    {
        var check = TransferCheck.Create(TestIbans.Turkish(source), TestIbans.Turkish(destination));

        Assert.Equal(kind, check.Kind);
        Assert.Equal(fast, check.FastAvailable);
    }

    [Fact]
    public void Foreign_iban_is_an_international_transfer()
    {
        Assert.Equal(TransferKind.International, TransferCheck.Create(TestIbans.Turkish("00064"), GermanIban).Kind);
    }

    [Fact]
    public void Kind_is_unknown_when_an_iban_is_invalid()
    {
        var check = TransferCheck.Create(TestIbans.Turkish("00064"), "TR00");

        Assert.Null(check.Kind);
        Assert.Equal(IbanError.InvalidLength, check.Destination.Error);
    }
}
