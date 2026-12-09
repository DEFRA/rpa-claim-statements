# Validation

What was run, with what result, and what was not.

## Environment

| Item | Value |
|---|---|
| Machine | The development machine used for the modernization (Windows, local Docker Desktop with Linux containers) |
| .NET SDK | 10.0.404 |
| Docker engine | 29.6.1 |
| Database | Local SQL Server Express (`RPA.ClaimStatements`), SQL login with least privilege |
| Source | Branch `modernize/02-cloud-readiness-v2`; the delivered version is the commit at the tip of that branch |

## Build and unit tests (criteria 2 and 3)

| Check | Command (from `RPA.ClaimStatements`) | Result |
|---|---|---|
| Release build | `dotnet build RPA.ClaimStatements.sln -c Release` | 0 errors, 1 warning (`SYSLIB0051` in `ClaimStatementValidationException`, present in the original code). |
| Unit tests, in a Linux container with the PDF renderer | `dotnet test RPA.ClaimStatements.sln -c Release` | **394 executed, 394 passed, 0 failed, 0 skipped** (`Web.Tests` 151, `Generator.Tests` 243). |
| Web image | `docker build --target production --build-arg BUILD_VERSION=<version> --build-arg VCS_REF=$(git rev-parse HEAD) --build-arg BUILD_DATE=<UTC time> -t <name> .` (from the repository root; add `--build-arg NUGET_SOURCE=<feed>` if nuget.org is not reachable) | Built; the labels `org.opencontainers.image.version`, `.revision` and `.created` carry the build arguments. |
| Generator image | Same command with `--target generator` | Built; labelled likewise. |

Skipped tests: none in the container run. The 21 PDF-rendering tests in `Generator.Tests` skip themselves on a machine
without Python and WeasyPrint 70.0 (the Windows development machine), so the suite is run in a Linux container that has
them: the .NET SDK parent image from the `Dockerfile`, the same Alpine packages and `/opt/weasyprint` taken from the
Generator image, and the source copied in without `bin` and `obj`. That container was a temporary harness and is not
in the repository.

## Smoke tests (criteria 4 and 5)

Run on the development machine against the local database and containers built from the delivered code.

| # | Smoke test | Result | Evidence |
|---|---|---|---|
| S1 | Web container starts and `/health/live` answers 200 | Passed | Container log and HTTP 200 |
| S2 | An unauthenticated request is redirected to the Entra sign-in | Passed | HTTP 302 to `login.microsoftonline.com`, callback `/signin-oidc` |
| S3 | Signed-in pages render (Home, Configuration, Scheme Year, Suppressions, Errors, Log) | Passed | Rendered in the container during the accessibility assessment ([docs/accessibility](../accessibility/wcag-2.2-assessment.md)). Role-by-role behaviour was not walked. |
| S4 | Generator with no arguments prints usage and exits 2 | Passed | Container run |
| S5 | Generator refuses to run while the schema has pending migrations | Passed | Observed on the unadopted local database: clear message, exit 1, no work done |
| S6 | Generator `I` (imports only) runs and exits 0 | Passed | Container run after the adoption script. All import switches are `Inactive` in this database, so no feed was read. |
| S7 | **Generator `BPS 1` produces a statement PDF end to end** | Passed | Labelled Generator image, local database, real `ClaimTemplate.docx`. A new synthetic claim (invented data, 10 ha, EUR 1,300) produced `RPA_OUT_BPS2018_ClmStmt_..._.pdf` (3 A4 pages, 38 KB), exit 0. Text extraction confirmed the identity block, Parts A to D, land units and EUR 1,300 / GBP 1,040 at rate 0.8; the payment row is marked as logged and no error was recorded. |
| S8 | PDF renderer in the container | Passed | WeasyPrint 70.0 in the Generator image produced S7; the 21 rendering tests pass with the same version (see above). |
| S9 | DAX AP mover script in the image (recent match, old file, non-matching file) | Passed | `/app/Scripts/move-dax-ap.sh`: matching file moved and source deleted; old and non-matching files left alone; exit 0. Further cases (read-only target, growing file, missing setting) were run on 30 November. |
| S10 | SFTP download against an SFTP server | Passed against a stand-in | A throwaway SFTP server on 30 November: wrong host key and wrong password refused; good run downloaded and deleted the remote files. The harness was temporary and is not in the repository. The real server was not reached. |
| S11 | Run lock against a real SQL Server | Passed against a stand-in | LocalDB on 3 December: a second acquire is refused, a killed session frees the lock, a new run can acquire it. Not Azure SQL. Two overlapping container runs were not demonstrated (the runs finish too quickly). |
| S12 | Tracking mail through Microsoft Graph | Not run | Needs an Exchange Online mailbox and the `Mail.Send` permission. Mail is off by default. |

The S7 claim was inserted into the local database with a local script that is not in the repository; the data is
synthetic and not a real claim.

## Findings during validation

- The local database needed the one-time adoption script (`RPA.ClaimStatements/Database/adopt-existing-database.sql`). After
  it ran, the app login still reported every migration as pending, because it could not read `dbo.__EFMigrationsHistory`.
  Granting `SELECT` on that table fixed it. This is now in the operator guide.

## Not run here

- Anything against Azure services: Azure SQL, managed identities, Key Vault, Application Insights, Azure Files mounts.
- Real feeds: SITI, DAX AP and AR, and XB files.
- PDF parity with the original output, and every template variant.
- Role-by-role behaviour of the Web pages with a real Entra tenant.
- An image vulnerability scan.

These are carried to [integrations.md](./integrations.md) and [known-limitations.md](./known-limitations.md).
