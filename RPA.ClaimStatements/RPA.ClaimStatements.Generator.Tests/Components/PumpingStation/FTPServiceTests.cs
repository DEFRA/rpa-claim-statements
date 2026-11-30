using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using Renci.SshNet;
using Renci.SshNet.Sftp;
using RPA.ClaimStatements.Generator.Components.PumpingStation;

namespace RPA.ClaimStatements.Generator.Tests.Components.PumpingStation
{
    [TestFixture]
    public class FTPServiceTests
    {
        Mock<ISftpClient> client;
        TestFTPService service;
        string destination;
        List<string> operations;
        readonly byte[] content = { 0, 13, 10, 128, 255 };

        [SetUp]
        public void SetUp()
        {
            destination = Path.Combine(Path.GetTempPath(), "FtpServiceTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(destination);
            operations = new List<string>();
            client = new Mock<ISftpClient>(MockBehavior.Strict);
            client.Setup(c => c.Connect());
            client.Setup(c => c.Dispose());
            client.Setup(c => c.ListDirectory("/feed", null)).Returns(new[]
            {
                RemoteFile("CTL_first.csv"), RemoteFile("CTL_second.csv"), RemoteFile("ignored.csv"), RemoteDirectory("CTL_directory.csv")
            });
            client.Setup(c => c.DownloadFile(It.IsAny<string>(), It.IsAny<Stream>(), null))
                .Callback((string remote, Stream output, Action<ulong> progress) =>
                {
                    operations.Add("get " + remote);
                    output.Write(content);
                });
            client.Setup(c => c.DeleteFile(It.IsAny<string>()))
                .Callback((string remote) =>
                {
                    string local = Path.Combine(destination, remote.Substring(remote.LastIndexOf('/') + 1));
                    Assert.That(File.ReadAllBytes(local), Is.EqualTo(content), "Publish complete bytes before removing remote file.");
                    operations.Add("delete " + remote);
                });
            service = new TestFTPService(client.Object);
            service.SetOptions("synthetic.invalid", "synthetic-user", "synthetic-password");
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(destination, true);
        }

        [Test]
        public void Download_CompletesAllControlsBeforeData_AndRemovesOnlyPublishedFiles()
        {
            service.Download("/feed", destination, "*.csv", "CTL_");

            Assert.That(operations, Is.EqualTo(new[]
            {
                "get /feed/CTL_first.csv", "delete /feed/CTL_first.csv",
                "get /feed/CTL_second.csv", "delete /feed/CTL_second.csv",
                "get /feed/first.csv", "delete /feed/first.csv",
                "get /feed/second.csv", "delete /feed/second.csv"
            }));
            Assert.That(Directory.GetFiles(destination).Select(Path.GetFileName), Is.EquivalentTo(
                new[] { "CTL_first.csv", "CTL_second.csv", "first.csv", "second.csv" }));
            client.Verify(c => c.Dispose(), Times.Once);
        }

        [Test]
        public void Download_MaskIsCaseInsensitive_AndQuestionMarkMatchesExactlyOneCharacter()
        {
            client.Setup(c => c.ListDirectory("/feed", null)).Returns(new[]
            {
                RemoteFile("CTL_A.CSV"), RemoteFile("CTL_AB.csv"), RemoteFile("CTL_.csv")
            });
            service.Download("/feed/", destination, "?.csv", "CTL_");
            Assert.That(operations, Is.EqualTo(new[]
            {
                "get /feed/CTL_A.CSV", "delete /feed/CTL_A.CSV", "get /feed/A.CSV", "delete /feed/A.CSV"
            }));
        }

        [Test]
        public void Download_FailedTransfer_LeavesNoPartialFileAndKeepsTheRemoteFile()
        {
            client.Setup(c => c.DownloadFile("/feed/CTL_first.csv", It.IsAny<Stream>(), null))
                .Callback((string remote, Stream output, Action<ulong> progress) => output.Write(content, 0, 2))
                .Throws(new IOException("Synthetic connection loss"));
            Assert.Throws<IOException>(() => service.Download("/feed", destination, "*.csv", "CTL_"));
            Assert.That(operations, Is.Empty);
            Assert.That(Directory.GetFiles(destination), Is.Empty);
        }

        [Test]
        public void Download_DeleteFailure_KeepsTheCompleteLocalFileAndStops()
        {
            client.Setup(c => c.DeleteFile("/feed/first.csv")).Throws(new IOException("Synthetic delete failure"));
            Assert.Throws<IOException>(() => service.Download("/feed", destination, "*.csv", "CTL_"));
            Assert.That(File.ReadAllBytes(Path.Combine(destination, "first.csv")), Is.EqualTo(content));
            Assert.That(File.Exists(Path.Combine(destination, "second.csv")), Is.False);
        }

        [TestCase("CTL_../bad.csv")]
        [TestCase("CTL_bad\\file.csv")]
        public void Download_UnsafeListedName_FailsBeforeAnyDownload(string name)
        {
            client.Setup(c => c.ListDirectory("/feed", null)).Returns(new[] { RemoteFile(name) });
            Assert.Throws<IOException>(() => service.Download("/feed", destination, "*", "CTL_"));
            Assert.That(operations, Is.Empty);
        }

        [Test]
        public void Download_WithoutPinnedHostKey_FailsBeforeConnecting()
        {
            string original = Environment.GetEnvironmentVariable(FTPService.HostKeyVariable);
            Environment.SetEnvironmentVariable(FTPService.HostKeyVariable, null);
            try
            {
                var real = new FTPService();
                real.SetOptions("synthetic.invalid", "synthetic-user", "synthetic-password");
                var error = Assert.Throws<InvalidOperationException>(() => real.Download("/feed", destination, "*.csv", "CTL_"));
                Assert.That(error.Message, Does.Contain(FTPService.HostKeyVariable));
            }
            finally
            {
                Environment.SetEnvironmentVariable(FTPService.HostKeyVariable, original);
            }
        }

        [TestCase("SHA256:abc123+/=", "abc123+/", true)]
        [TestCase("abc123", "abc123", true)]
        [TestCase("abc123", "ABC123", false)]
        [TestCase("abc123", "other", false)]
        public void MatchesFingerprint_IgnoresPrefixAndPaddingButIsCaseSensitive(string expected, string actual, bool trusted)
        {
            Assert.That(FTPService.MatchesFingerprint(expected, actual), Is.EqualTo(trusted));
        }

        private static ISftpFile RemoteFile(string name)
        {
            var file = new Mock<ISftpFile>();
            file.SetupGet(f => f.Name).Returns(name);
            file.SetupGet(f => f.IsRegularFile).Returns(true);
            return file.Object;
        }

        private static ISftpFile RemoteDirectory(string name)
        {
            var file = new Mock<ISftpFile>();
            file.SetupGet(f => f.Name).Returns(name);
            file.SetupGet(f => f.IsRegularFile).Returns(false);
            return file.Object;
        }

        private sealed class TestFTPService : FTPService
        {
            readonly ISftpClient client;

            public TestFTPService(ISftpClient client)
            {
                this.client = client;
            }

            protected override ISftpClient CreateClient()
            {
                return client;
            }
        }
    }
}
