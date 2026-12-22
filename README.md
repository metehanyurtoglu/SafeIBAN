# SafeIBAN

An HTTP API that checks IBANs and tells you which Turkish bank they belong to.
Built with .NET 10 and Azure Functions.

```bash
curl https://<your-app>/v1/ibans/validate \
  -H "x-functions-key: <key>" -H "Content-Type: application/json" \
  -d '{"iban": "TR33 0006 1005 1978 6457 8413 26"}'
```

```json
{
  "isValid": true,
  "country": "TR",
  "formatted": "TR33 0006 1005 1978 6457 8413 26",
  "bankCode": "00061",
  "accountNumber": "0519786457841326"
}
```

`bank` is added when the bank code is known. For an invalid IBAN, `error` says
what is wrong: `invalidLength`, `invalidStructure`, `invalidChecksum`,
`unsupportedCountry` or `empty`.

| Endpoint | |
| --- | --- |
| `POST /v1/ibans/validate` | Validate one IBAN |
| `POST /v1/ibans/validate-batch` | Validate up to 100 IBANs |
| `POST /v1/transfers/check` | Same bank, domestic or international, and whether FAST can be used |
| `GET /v1/banks` | Turkish banks, e-money institutions and PTT |
| `GET /health` | Health check, no key needed |

The full description is in [openapi.yaml](openapi.yaml).

## What it does not do

A valid IBAN has the right format and check digits. That does not mean the account
exists or belongs to the person you think it does; only the bank can confirm that.

## Design notes

- IBANs are accepted only in the request body and are never logged, so they do not
  end up in URLs or telemetry.
- Nothing is stored. The service has no database.
- The check runs in `SafeIban.Core`, which has no dependencies and can be used
  without the API.
- Bank codes are in [banks.json](src/SafeIban.Core/Data/banks.json). FAST membership
  follows the [central bank's participant list](https://www.tcmb.gov.tr/wps/wcm/connect/fast/katilimcilar),
  last compared in December 2026.
- Country formats are in [countries.json](src/SafeIban.Core/Data/countries.json), in
  the notation of the SWIFT IBAN registry.

## Running locally

You need the .NET 10 SDK and
[Azure Functions Core Tools](https://learn.microsoft.com/azure/azure-functions/functions-run-local).

```bash
cd src/SafeIban.Functions
cp local.settings.example.json local.settings.json
func start --port 7226
```

Run the tests with `dotnet test` in the root folder.
