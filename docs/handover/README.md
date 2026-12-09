# Handover package: RPA Claim Statements

This folder is the evidence for the agreed Definition of Done (DoD). The DoD is scoped ("where technically feasible",
"available", "preliminary"), and each status is measured against its wording. What is beyond the development
environment, or belongs to a downstream team, is listed as an open item rather than left out.

Status values: `Met`, `Met, with open items`, `Not met`.

| # | Criterion | Status | Evidence and notes | Open items |
|---|---|---|---|---|
| 1 | Code modernization | Met | The modernized source is in this repository, branch `modernize/02-cloud-readiness-v2`. Summary of the changes: .NET Framework 4.5 to .NET 10, MVC to Razor Pages, Entity Framework 6 to EF Core with migrations, Windows to Linux containers, FTP to SFTP, SMTP to Microsoft Graph, EPPlus to ExcelDataReader, a SQL run lock, and a shell DAX file mover. See the [README](../../README.md) and the [developer guide](../developer-guide.md). | None |
| 2 | Build validation | Met | Release build: 0 errors. Both container images build. Commands and results in [validation.md](./validation.md). | None |
| 3 | Unit testing | Met | 394 tests executed in a Linux container with the PDF renderer: 394 passed, 0 failed, 0 skipped. See [validation.md](./validation.md). | None |
| 4 | Functional validation | Met, with open items | Twelve smoke tests: eleven run and passed, including a statement PDF produced end to end (S7); S12 (live mail) was not run. See [validation.md](./validation.md). Relies on the DoD qualifier "where technically feasible": real feeds, the real SFTP server and live mail need downstream environments. | L2 SFTP server, L3 Graph mail, L10 DAX AR feed |
| 5 | System validation | Met, with open items | Web and Generator containers run against a local SQL Server (smoke tests S1 to S11 in [validation.md](./validation.md)). Relies on the DoD qualifier "available development environment": no Azure services were available. | L4 Azure SQL run lock, L9 persistent folders and mounts |
| 6 | Dependencies and integrations | Met, with open items | Every dependency, what was checked here and what Atos must test: [integrations.md](./integrations.md). | The downstream tests listed in [integrations.md](./integrations.md) |
| 7 | Accessibility | Met, with open items | WCAG 2.2 AA assessment of 8 December 2026 on the sampled pages: 16 criteria pass, 18 fail, 15 are not applicable and 6 were not tested. These are counts of assessed criteria, not a conformance percentage. Fixes were agreed to be out of scope. Report, scan results and findings: [accessibility assessment](../accessibility/wcag-2.2-assessment.md). | L16 known gaps; independent testing by Defra and Atos |
| 8 | Defect handling | Met, with open items | Every modernization-origin item is fixed or has a proposed disposition: [known-limitations.md](./known-limitations.md). | L1 to L18 for agreed disposition |
| 9 | Handover package | Met | This folder, plus the [README](../../README.md), [developer guide](../developer-guide.md) and [operator guide](../operator-guide.md). | None |
| 10 | Version identification | Met | The delivered code is the commit at the tip of branch `modernize/02-cloud-readiness-v2`; its SHA is given in the handover message. The build command that stamps the commit, version and date into the image labels is in [validation.md](./validation.md). A tag is optional. | None |

## How to read this package

1. Start with this table, then [validation.md](./validation.md) for what was run.
2. Use [integrations.md](./integrations.md) as the test list for downstream environments.
3. Use [known-limitations.md](./known-limitations.md) for what is open and who owns it.
4. The operator guide describes how to deploy and run the application, including the folders and mounts.
