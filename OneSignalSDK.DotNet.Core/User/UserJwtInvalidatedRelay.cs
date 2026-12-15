using System;
using System.Collections.Generic;

namespace OneSignalSDK.DotNet.Core.User
{
    // Holds each invalidated external ID until a token is stored for it or the user logs out, and
    // replays what it holds to every newly added handler. Native Android never replays, and a 401
    // can land before any handler is attached. Delivery and replay share one lock so a new
    // invalidation can't overtake older ones.
    internal sealed class UserJwtInvalidatedRelay
    {
        private readonly object _lock = new object();
        private readonly List<string> _held = new List<string>();
        private readonly object _sender;
        private EventHandler<UserJwtInvalidatedEventArgs>? _handlers;

        public UserJwtInvalidatedRelay(object sender)
        {
            _sender = sender;
        }

        public void Add(EventHandler<UserJwtInvalidatedEventArgs>? handler)
        {
            if (handler == null)
                return;
            lock (_lock)
            {
                _handlers += handler;
                // A handler may answer synchronously, which edits _held.
                foreach (var externalId in _held.ToArray())
                {
                    if (_held.Contains(externalId))
                        handler(_sender, new UserJwtInvalidatedEventArgs(externalId));
                }
            }
        }

        public void Remove(EventHandler<UserJwtInvalidatedEventArgs>? handler)
        {
            if (handler == null)
                return;
            lock (_lock)
            {
                _handlers -= handler;
            }
        }

        public void Invalidated(string? externalId)
        {
            if (string.IsNullOrEmpty(externalId))
                return;
            lock (_lock)
            {
                if (!_held.Contains(externalId!))
                    _held.Add(externalId!);
                _handlers?.Invoke(_sender, new UserJwtInvalidatedEventArgs(externalId!));
            }
        }

        public void Answered(string externalId)
        {
            lock (_lock)
            {
                _held.Remove(externalId);
            }
        }

        public void Clear()
        {
            lock (_lock)
            {
                _held.Clear();
            }
        }
    }
}
