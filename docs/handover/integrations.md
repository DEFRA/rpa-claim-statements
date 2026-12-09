# Integrations and dependencies

Every external system or service the application touches, what was checked here, and what Atos needs to test in a
downstream environment. Configuration details are in the [README](../../README.md) and the
[operator guide](../operator-guide.md).

| Dependency | Direction and protocol | Configured by | Checked here | For Atos to test |
|---|---|---|---|---|
| **SQL database** (Azure SQL Database) | Read and write, SQL over TLS | `ConnectionStrings__ClaimStatementsContext` (managed identity in Azure); folders and switches in `CS.Folders` and `CS.Configuration` | Local SQL Server Express with a SQL login. Schema check, adoption script, run lock and a full generation run work. | Managed-identity login and permissions (including `SELECT` on `dbo.__EFMigrationsHistory`), adoption script or migration bundle, the real `CS.Folders` rows, long runs on Azure SQL |
| **Entra ID sign-in** | Inbound users, OpenID Connect | `AzureAd__*`, client credential | Redirect to the sign-in works; pages render with a test session. | App roles per user, the real tenant registration, redirect URIs, session behaviour |
| **Azure Files shares** | Read and write, SMB mounts | Mounts at the `CS.Folders` paths; `Templates` mounted read-only | Not checked. Local bind mounts only. | Every mount in both the Web and Generator containers, writable by UID 1000, the downstream PDF share (another subscription), `.part` and rename behaviour on SMB |
| **SITI SFTP server** | Download then delete, SFTP | `SITI FTP` row in `CS.Folders`, `Sftp__HostKeySha256` | Throwaway SFTP server only. | Real server: port, password versus key, host key fingerprint, remote path and mask, delete rights, network route |
| **DAX AP files and mover** | Files written by DAX, moved by a scheduled job | `DAX_AP_SOURCE`, `DAX_AP_TARGET`; `DAX AP Inbound` row | Script run in the image against local folders. | The scheduled job and its two `subPath` mounts, the schedule before the Generator job, real file names, the inbound mask (must not be `*`) |
| **DAX AR files** | Files read from a folder | `DAX AR Inbound` row | Not checked. | How the AR files arrive in the inbound folder is unknown |
| **Cross-border (XB) CSV** | File read from a folder, produced outside this solution | `XB Inbound` row, `XB Load` switch | Not checked. | Whether it is still in use (reported retired) and, if so, its owner and delivery route |
| **Microsoft Graph mail** | Outbound HTTPS | `Mail__Enabled`, `Mail__ManagedIdentityClientId`, `Email Account` | Not checked. Mail is off by default. | Exchange Online mailbox, `Mail.Send` scoped to that mailbox, identity on both Web and Generator, egress to `graph.microsoft.com` |
| **Application Insights** | Outbound telemetry | `APPLICATIONINSIGHTS_CONNECTION_STRING`, `Telemetry__ManagedIdentityClientId` | Not checked. Off unless configured. | Ingestion, roles on the identity |
| **Data Protection keys** | Blob and Key Vault | `DataProtection__*` | Unit tests of the settings only. | Blob container, Key Vault key, roles, sessions surviving a restart and a second replica |
| **Key Vault secrets** | Resolved by the platform | Container Apps secret references | Not checked. | Secret references for the client credential and any SQL credential |
| **PDF renderer** (Python 3 and WeasyPrint 70.0, inside the image) | Local process | Built into the image | A synthetic claim rendered to a correct PDF from the labelled image (S7); the 21 rendering tests pass. | Output compared with the original statements, memory and CPU with up to 16 parallel renders |
| **Front-end internet links** | Browser to Font Awesome (cdnjs) and Google Fonts | Hard-coded in the page layout | Not checked. | Whether the users' network allows these hosts |

Run exclusion across containers uses a SQL application lock. A second Generator job, Web trigger or Web import started while a
run is active is refused, so schedule them not to overlap. The DAX mover is not part of that lock; it needs its own schedule,
earlier than the Generator job.
