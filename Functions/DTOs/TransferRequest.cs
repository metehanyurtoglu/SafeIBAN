namespace Functions.DTos
{
    public class TransferRequest
    {
        public string SourceIban { get; set; } = string.Empty;
        public string DestinationIban { get; set; } = string.Empty;
    }
}
