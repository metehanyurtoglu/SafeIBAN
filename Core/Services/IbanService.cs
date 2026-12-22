using Core.Constants;
using Core.Enums;
using Core.Interfaces;
using Core.Models;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;

namespace Core.Services
{
    public class IbanService : IIbanService
    {
        private readonly ILogger<IbanService> _logger;
        private readonly IIbanValidator _validator;

        private const string IBAN_REGEX = @"^TR\d{24}$";

        public IbanService(ILogger<IbanService> logger, IIbanValidator validator)
        {
            _logger = logger;
            _validator = validator;
        }

        /// <summary>
        /// Validates a single TR IBAN based on format, length, and ISO 7064 Mod 97-10 checksum.
        /// </summary>
        public IbanValidationResult Validate(string iban)
        {
            // Check for null or empty input
            if (string.IsNullOrWhiteSpace(iban))
            {
                _logger.LogWarning("Validation failed. IBAN input is null or empty.");

                return new IbanValidationResult
                {
                    IsValid = false,
                    Message = "IBAN cannot be empty."
                };
            }

            // Normalize: remove whitespace and convert to uppercase
            var cleanIban = iban.Replace(" ", "").Replace("\t", "").ToUpper();
            var maskedIban = _validator.Mask(cleanIban);

            // Regex validation for TR format
            if (!_validator.IsValidFormat(cleanIban))
            {
                _logger.LogWarning("Invalid IBAN format. Must start with 'TR' followed by 24 digits. Input: {Iban}", maskedIban);

                return new IbanValidationResult
                {
                    IsValid = false,
                    Message = "Invalid IBAN format. Must start with 'TR' followed by 24 digits.",
                    FormattedIban = cleanIban
                };
            }

            // Mathematical checksum validation (Mod97)
            if (!_validator.CheckMod97(cleanIban))
            {
                _logger.LogWarning("Invalid checksum. The IBAN is mathematically incorrect. Input: {Iban}", maskedIban);

                return new IbanValidationResult
                {
                    IsValid = false,
                    Message = "Invalid checksum. The IBAN is mathematically incorrect.",
                    FormattedIban = cleanIban
                };
            }

            // Resolve bank information from constant dictionary
            var bankCode = cleanIban.Substring(4, 5);
            var bankName = BankConstants.Banks.TryGetValue(bankCode, out var name) ? name : "Unknown Bank / Other";

            _logger.LogInformation("Validation successful. Resolved Bank: {BankName}, Iban: {Iban}", bankName, maskedIban);

            return new IbanValidationResult
            {
                IsValid = true,
                Message = "Validation successful.",
                BankName = bankName,
                BankCode = bankCode,
                FormattedIban = cleanIban
            };
        }

        /// <summary>
        /// Processes multiple IBANs in a single batch.
        /// </summary>
        public List<IbanValidationResult> ValidateBatch(List<string> ibans)
        {
            if (ibans == null || ibans.Count == 0)
            {
                _logger.LogWarning("Batch validation requested with an empty list.");

                return new List<IbanValidationResult>();
            }

            _logger.LogInformation("Starting batch validation for {Count} items.", ibans.Count);

            return ibans.Select(Validate).ToList();
        }

        /// <summary>
        /// Compares source and destination IBANs to determine transfer compatibility and type.
        /// </summary>
        public TransferValidationResult ValidateTransfer(string sourceIban, string destinationIban)
        {
            var sourceResult = Validate(sourceIban);
            var destResult = Validate(destinationIban);

            var transferResult = new TransferValidationResult
            {
                SourceIbanResult = sourceResult,
                DestinationIbanResult = destResult
            };

            // If either IBAN is invalid, transfer is not possible
            if (!sourceResult.IsValid || !destResult.IsValid)
            {
                _logger.LogWarning("Transfer validation failed due to invalid IBANs.");

                transferResult.CanTransfer = false;
                transferResult.Message = "One or both IBANs are invalid. Transfer cannot be initiated.";
                transferResult.TransferType = TransferType.Unknown;

                return transferResult;
            }

            // Compare bank codes to distinguish between Intra-bank (Havale) and Inter-bank (EFT/FAST)
            bool isSameBank = sourceResult.BankCode == destResult.BankCode;

            transferResult.CanTransfer = true;
            transferResult.TransferType = isSameBank ? TransferType.Internal : TransferType.External;
            transferResult.Message = isSameBank
                ? "Intra-bank transfer (Havale) detected."
                : "Inter-bank transfer (EFT/FAST) detected.";

            _logger.LogInformation("Transfer validation successful. Type: {TransferType}", transferResult.TransferType);

            return transferResult;
        }
    }
}
