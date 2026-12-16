using System;
using System.Collections.Generic;

namespace OneSignalSDK.DotNet.Core.User
{
    // Used on Android, where native neither replays an invalidation nor keeps it for a listener
    // added later, and a 401 can land before any handler is attached. Holds each invalidated
    // external ID until a token is stored for it (logout included, as native iOS does) and replays
    // what it holds to every newly added handler.
    //
    // Handlers run outside the lock: one that blocks until another thread calls Login,
    // UpdateUserJwt, += or -= would otherwise deadlock. Invalidations from different threads may
    // therefore reach handlers in either order.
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
            string[] pending;
            lock (_lock)
            {
                _handlers += handler;
                pending = _held.ToArray();
            }
            foreach (var externalId in pending)
            {
                // An earlier replay, or another thread, may have answered it meanwhile.
                if (IsHeld(externalId))
                    Invoke(handler, externalId);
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
            EventHandler<UserJwtInvalidatedEventArgs>? handlers;
            lock (_lock)
            {
                if (!_held.Contains(externalId!))
                    _held.Add(externalId!);
                handlers = _handlers;
            }
            if (handlers == null)
                return;
            foreach (
                EventHandler<UserJwtInvalidatedEventArgs> handler in handlers.GetInvocationList()
            )
                Invoke(handler, externalId!);
        }

        public void Answered(string externalId)
        {
            lock (_lock)
            {
                _held.Remove(externalId);
            }
        }

        private bool IsHeld(string externalId)
        {
            lock (_lock)
            {
                return _held.Contains(externalId);
            }
        }

        // A throwing handler must not stop the others, or reach the native thread that delivered
        // the invalidation.
        private void Invoke(EventHandler<UserJwtInvalidatedEventArgs> handler, string externalId)
        {
            try
            {
                handler(_sender, new UserJwtInvalidatedEventArgs(externalId));
            }
            catch (Exception e)
            {
                System.Diagnostics.Debug.WriteLine(
                    "OneSignal: UserJwtInvalidated handler threw: " + e.Message
                );
            }
        }
    }
}
