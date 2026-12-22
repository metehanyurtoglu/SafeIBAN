namespace SafeIban.Core;

public static class BankDirectory
{
    private static readonly Dictionary<string, Bank> Banks =
        EmbeddedJson.Read<List<Bank>>("banks.json").ToDictionary(bank => bank.Code);

    public static IReadOnlyCollection<Bank> All => Banks.Values;

    public static Bank? Find(string code) => Banks.GetValueOrDefault(code);
}
