using Core.Enums;

namespace Core.Models
{
    public class TransferValidationResult
    {
        public bool CanTransfer { get; set; }
        public string Message { get; set; } = string.Empty;
        public TransferType TransferType { get; set; }
        public string TransferTypeName => TransferType.ToString();
        public IbanValidationResult SourceIbanResult { get; set; } = null!;
        public IbanValidationResult DestinationIbanResult { get; set; } = null!;
    }
}
