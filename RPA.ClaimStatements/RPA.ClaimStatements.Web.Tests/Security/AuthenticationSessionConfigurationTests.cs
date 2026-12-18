using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using RPA.ClaimStatements.Web.Security;

namespace RPA.ClaimStatements.Web.Tests.Security
{
    [TestFixture]
    [Category("Authentication Session Configuration")]
    public class AuthenticationSessionConfigurationTests
    {
        [Test]
        public void Test_GetInactivityTimeout_Defaults_To_30_Minutes_When_Unset()
        {
            IConfiguration configuration = Build(new Dictionary<string, string>());

            TimeSpan timeout = AuthenticationSessionConfiguration.GetInactivityTimeout(configuration);

            Assert.AreEqual(TimeSpan.FromMinutes(30), timeout);
        }

        [TestCase("15", 15)]
        [TestCase("60", 60)]
        public void Test_GetInactivityTimeout_Honours_Configured_Value(string configuredMinutes, int expectedMinutes)
        {
            IConfiguration configuration = Build(new Dictionary<string, string>
            {
                ["Authentication:InactivityTimeoutMinutes"] = configuredMinutes
            });

            TimeSpan timeout = AuthenticationSessionConfiguration.GetInactivityTimeout(configuration);

            Assert.AreEqual(TimeSpan.FromMinutes(expectedMinutes), timeout);
        }

        [TestCase("0")]
        [TestCase("-5")]
        public void Test_GetInactivityTimeout_Throws_On_NonPositive_Value(string configuredMinutes)
        {
            IConfiguration configuration = Build(new Dictionary<string, string>
            {
                ["Authentication:InactivityTimeoutMinutes"] = configuredMinutes
            });

            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
                () => AuthenticationSessionConfiguration.GetInactivityTimeout(configuration));

            StringAssert.Contains("Authentication:InactivityTimeoutMinutes", ex.Message);
        }

        private static IConfiguration Build(Dictionary<string, string> values) =>
            new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
