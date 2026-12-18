using System;
using Microsoft.Extensions.Configuration;

namespace RPA.ClaimStatements.Web.Security
{
    /// <summary>
    /// Resolves the sign-in cookie's inactivity timeout from configuration. Per the DDTS NFR, user
    /// sessions must terminate after inactivity and require re-authentication (via the Entra ID
    /// challenge) before access resumes. The threshold is configurable via
    /// <c>Authentication:InactivityTimeoutMinutes</c> (environment variable
    /// <c>Authentication__InactivityTimeoutMinutes</c>) so it can be tuned per environment without a
    /// code change; it defaults to 30 minutes when not set.
    /// </summary>
    public static class AuthenticationSessionConfiguration
    {
        private const int DefaultInactivityTimeoutMinutes = 30;

        public static TimeSpan GetInactivityTimeout(IConfiguration configuration)
        {
            int minutes = configuration.GetValue("Authentication:InactivityTimeoutMinutes", DefaultInactivityTimeoutMinutes);

            if (minutes <= 0)
            {
                throw new InvalidOperationException(
                    "Configuration 'Authentication:InactivityTimeoutMinutes' must be a positive number of minutes.");
            }

            return TimeSpan.FromMinutes(minutes);
        }
    }
}
