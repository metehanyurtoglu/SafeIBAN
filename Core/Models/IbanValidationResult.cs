namespace Core.Models
{
    public class IbanValidationResult
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? BankName { get; set; }
        public string? BankCode { get; set; }
        public string? FormattedIban { get; set; }
    }
}
