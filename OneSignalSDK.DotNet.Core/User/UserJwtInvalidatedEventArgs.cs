using System;

namespace OneSignalSDK.DotNet.Core.User
{
    /// <summary>
    /// The <see cref="EventArgs"/> for the <see cref="IUserManager.UserJwtInvalidated"/> event.
    /// </summary>
    public sealed class UserJwtInvalidatedEventArgs : EventArgs
    {
        /// <summary>
        /// The external ID of the user that needs a new JWT.
        /// </summary>
        public string ExternalId { get; }

        public UserJwtInvalidatedEventArgs(string externalId)
        {
            ExternalId = externalId;
        }
    }
}
