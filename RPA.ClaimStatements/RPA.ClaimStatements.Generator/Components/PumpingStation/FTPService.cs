using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Renci.SshNet;

namespace RPA.ClaimStatements.Generator.Components.PumpingStation
{
    // Downloads the SITI files over SFTP. The class keeps its original name; the contract (host, user, password,
    // path and mask from CS.Folders) is unchanged. The host may carry a port ("host:2222"); the default is 22.
    public class FTPService : IFTPService
    {
        public const string HostKeyVariable = "Sftp__HostKeySha256";

        string hostName;
        string userName;
        string password;

        public void SetOptions(string hostName, string userName, string password)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(hostName);
            ArgumentException.ThrowIfNullOrWhiteSpace(userName);
            this.hostName = hostName;
            this.userName = userName;
            this.password = password;
        }

        protected virtual ISftpClient CreateClient()
        {
            // Fail closed: without the pinned fingerprint the credentials could be sent to any server.
            string expected = Environment.GetEnvironmentVariable(HostKeyVariable);
            if (string.IsNullOrWhiteSpace(expected))
            {
                throw new InvalidOperationException(HostKeyVariable + " is not set. Supply the SHA256 fingerprint of the SFTP server's host key.");
            }

            string host = hostName;
            int port = 22;
            int separator = host.LastIndexOf(':');
            if (separator > 0 && int.TryParse(host.AsSpan(separator + 1), out int parsed))
            {
                host = host.Substring(0, separator);
                port = parsed;
            }

            var client = new SftpClient(host, port, userName, password);
            client.HostKeyReceived += (_, e) => e.CanTrust = MatchesFingerprint(expected, e.FingerPrintSHA256);
            return client;
        }

        // Accepts the "SHA256:" prefix that ssh-keygen prints; the padding is not significant.
        internal static bool MatchesFingerprint(string expected, string actual)
        {
            static string Normalize(string value) => value.Trim().Replace("SHA256:", "").TrimEnd('=');
            return string.Equals(Normalize(expected), Normalize(actual), StringComparison.Ordinal);
        }

        public void Download(string from, string to, string mask, string controlPrefix)
        {
            string directory = string.IsNullOrEmpty(from) ? "." : from.TrimEnd('/');
            if (directory.Length == 0)
            {
                directory = "/";
            }

            // SFTP has no get-by-mask, so list the folder and match * and ? here.
            var pattern = new Regex("\\A" + Regex.Escape(controlPrefix + mask).Replace("\\*", ".*").Replace("\\?", ".") + "\\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline);
            using (var client = CreateClient())
            {
                client.Connect();

                var controls = client.ListDirectory(directory)
                    .Where(item => item.IsRegularFile && pattern.IsMatch(item.Name))
                    .Select(item => RemotePath(directory, item.Name)).ToArray();

                // The legacy batch completes every control transfer before starting any data transfer.
                foreach (string control in controls)
                {
                    DownloadAndRemove(client, control, to);
                }

                foreach (string control in controls)
                {
                    string dataFile = control.Replace(controlPrefix, "");
                    DownloadAndRemove(client, dataFile, to);

                    Console.WriteLine("Downloaded {0}", dataFile);
                }
            }
        }

        // The names come from an external server, so refuse anything that could leave the destination folder.
        private static string RemotePath(string directory, string name)
        {
            if (string.IsNullOrEmpty(name) || name == "." || name == ".."
                || name.IndexOfAny(new[] { '/', '\\', ':', '*', '?', '\r', '\n' }) >= 0)
            {
                throw new IOException("The SFTP listing contains an unsafe SITI filename.");
            }
            return directory.TrimEnd('/') + "/" + name;
        }

        private static void DownloadAndRemove(ISftpClient client, string remotePath, string destination)
        {
            string name = remotePath.Substring(remotePath.LastIndexOf('/') + 1);
            string temporary = Path.Combine(destination, ".csg-download-" + Guid.NewGuid().ToString("N") + ".part");
            try
            {
                using (var stream = File.Create(temporary))
                {
                    client.DownloadFile(remotePath, stream);
                }
                File.Move(temporary, Path.Combine(destination, name), true);
                client.DeleteFile(remotePath);
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }
}
