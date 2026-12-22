using System;

namespace Core.Interfaces
{
    public interface IIbanValidator
    {
        bool IsValidFormat(ReadOnlySpan<char> iban);
        bool CheckMod97(ReadOnlySpan<char> iban);
        string Mask(ReadOnlySpan<char> iban);
    }
}
