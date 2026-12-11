using System;

namespace OneSignalSDK.DotNet.Core.User
{
    /// <summary>
    /// Raised when the JWT supplied for a user is no longer accepted. Mint a fresh token and
    /// hand it back through <see cref="IOneSignal.UpdateUserJwt(string, string)"/>.
    /// </summary>
    public sealed class UserJwtInvalidatedEventArgs : EventArgs
    {
        /// <summary>
        /// The external ID of the user whose JWT was invalidated.
        /// </summary>
        public string ExternalId { get; }

        public UserJwtInvalidatedEventArgs(string externalId)
        {
            ExternalId = externalId;
        }
    }
}
