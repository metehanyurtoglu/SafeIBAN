using Core.Interfaces;
using System;

namespace Core.Validators
{
    /// <summary>
    /// Core logic for validating Turkish IBANs, processing batches, and verifying transfers.
    /// </summary>
    public class IbanValidator : IIbanValidator
    {
        public bool IsValidFormat(ReadOnlySpan<char> iban)
        {
            if (iban.Length != 26) return false;
            // First 2 characters must be TR
            if (iban[0] != 'T' || iban[1] != 'R') return false;

            // The remaining 24 characters must be digits
            for (int i = 2; i < 26; i++)
            {
                if (!char.IsAsciiDigit(iban[i])) return false;
            }

            return true;
        }

        public bool CheckMod97(ReadOnlySpan<char> iban)
        {
            if (iban.Length != 26) return false;

            int checksum = 0;

            // First process characters from index 4 to 25
            for (int i = 4; i < 26; i++)
            {
                checksum = ProcessCharForMod97(iban[i], checksum);
            }

            // Then process first 4 characters (TR + check digits)
            for (int i = 0; i < 4; i++)
            {
                checksum = ProcessCharForMod97(iban[i], checksum);
            }

            return checksum == 1;
        }

        private static int ProcessCharForMod97(char c, int currentChecksum)
        {
            if (c >= '0' && c >= '0' && c <= '9')
            {
                return (currentChecksum * 10 + (c - '0')) % 97;
            }
            else if (c >= 'A' && c <= 'Z')
            {
                int val = c - 'A' + 10;
                // Letters map to 2 digits (e.g. A=10, ..., Z=35). Multiply by 10 then add tens and units.
                currentChecksum = (currentChecksum * 10 + (val / 10)) % 97;
                return (currentChecksum * 10 + (val % 10)) % 97;
            }
            
            return currentChecksum;
        }

        public string Mask(ReadOnlySpan<char> iban)
        {
            if (iban.IsEmpty || iban.Length < 10) return "****";

            // Security: Keep first 4 (TR+Check) and last 4 digits visible
            return $"{iban[..4]}********{iban[^4..]}";
        }
    }
}
