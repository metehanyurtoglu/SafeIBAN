using Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core
{
    public interface IIbanService
    {
        IbanValidationResult Validate(string iban);

        List<IbanValidationResult> ValidateBatch(List<string> ibans);

        TransferValidationResult ValidateTransfer(string sourceIban, string destinationIban);
    }
}
