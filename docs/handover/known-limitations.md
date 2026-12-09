# Known limitations and residual risks

Unresolved items and risks at handover. `Origin` says whether the item comes from the modernization, from the original
code, or from the environment. Every item from the modernization is either fixed or has a proposed disposition here.
The IDs are referenced from the open-items column of the [README](./README.md) table.

| ID | Item | Origin | Impact | Proposed disposition |
|---|---|---|---|---|
| L1 | **PDF output not compared with the original.** The renderer changed (WeasyPrint 70.0); fonts and layout differ, and no template variant was reviewed side by side. A synthetic claim renders correctly (smoke test S7). | Modernization | Statements may look different from before | Atos or the business compares real statements for every template variant before go-live |
| L2 | **SFTP not validated against the real server.** Port, authentication method, host key and folder layout are unconfirmed. | Modernization | The SITI import fails until configured; the run continues with stale data | Atos test with the real server; add key authentication only if the server needs it |
| L3 | **Graph mail not validated.** Needs the mailbox, the scoped `Mail.Send` permission and the identity on both Web and Generator. | Modernization | The tracking report is not sent; mail is off by default | Platform and Exchange owners provide the prerequisites, then Atos tests |
| L4 | **Run lock tested on a local SQL Server only.** Long runs over an idle connection on Azure SQL were not tested. | Modernization | A dropped connection stops the run with "The run lock was lost" | Atos runs one long generation on Azure SQL |
| L5 | **Runtime identity needs `SELECT` on `dbo.__EFMigrationsHistory`.** Without it every migration is reported as pending and nothing runs. | Modernization | Application refuses to start a run | Database owner grants it (operator guide) |
| L6 | **Database adoption.** An existing database needs the adoption script once; deployed environments never migrate at startup. | Modernization | No run until applied | Database owner, after comparing the schema |
| L7 | **No image vulnerability scan was run.** NuGet packages had no reported vulnerabilities at the last audit; Alpine, Python and WeasyPrint packages were not scanned. | Environment | Unknown base-image issues | Scan in the delivery pipeline |
| L8 | **Up to 16 parallel PDF renders;** memory and CPU per render were not measured. | Modernization | Out-of-memory kills if the job is under-sized | Size and measure on the target environment |
| L9 | **Persistent folders are not provisioned.** The mounts, their paths in `CS.Folders`, and the location of the archive folders are decisions for the platform and database owners. | Environment | Imports and PDF output do nothing useful until set up | Platform and database owners; see the operator guide |
| L10 | **DAX AR files:** how they reach the inbound folder is unknown. | Original | The AR import may have no input | Business and DAX owner |
| L11 | **Orphaned SITI data file.** The control file is deleted on the server before its data file is fetched; a failed data download is not retried. | Original (kept on purpose) | A file may need to be resent | Monitor "Unable to download SITI data"; ask the sender to resend |
| L12 | **Download failures are not fatal.** The run continues with the files already received, so statements can use stale SITI data. | Original | Statements based on old data | Alert on the error record |
| L13 | **Crash recovery is unchanged.** The run lock prevents overlap, but a run that stops halfway is not reconciled. | Original | Partial batches need a manual check | Review the error and log tables after a failed run |
| L14 | **Two pages link to actions that do not exist** (`Home/Upload` and `Home/ForceGeneration` return 404). | Original | Manual upload and force generation do not work | Business decides whether to build or remove them |
| L15 | **Bootstrap 3.0.0 and jQuery 1.10.2 remain** (end of life, known medium advisories); fonts and icons load from the internet. | Original (kept by decision) | Front-end security and availability risk | Separate front-end upgrade |
| L16 | **WCAG 2.2 AA: the interface does not conform** (see [the assessment](../accessibility/wcag-2.2-assessment.md)). Fixes were not in scope and independent testing stays with Defra and Atos. | Original | Accessibility gaps listed in the assessment | Defra and Atos decide which to fix |
| L17 | **Cross-border and FDMR integrations are reported retired** but not removed. The XB import and the `FDMR.Extract` table remain in the code and the schema. | Original | None if truly retired | Confirm with the owners; revive from the repository if needed |
| L18 | **Entra sign-in supports a client secret only.** A certificate or federated credential would be better. | Modernization | Secret rotation burden | Small code change if the identity team asks for it |
