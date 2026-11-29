using System;
using System.Collections.Concurrent;

namespace VLXD_PRO.Security
{
    /// <summary>
    /// Thread-safe manager for real-time user presence (Online / Offline status)
    /// </summary>
    public static class UserPresenceManager
    {
        // Store username (normalized lowercase) -> last activity timestamp
        private static readonly ConcurrentDictionary<string, DateTime> _activeUsers = 
            new ConcurrentDictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        // Consider offline if no heartbeat or activity for more than 10 minutes
        private static readonly TimeSpan OnlineTimeout = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Explicitly marks a user as online upon successful login
        /// </summary>
        public static void SetOnline(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return;
            _activeUsers[username.Trim()] = DateTime.Now;
        }

        /// <summary>
        /// Updates the activity timestamp (heartbeat) for an active user session
        /// </summary>
        public static void Heartbeat(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return;
            _activeUsers[username.Trim()] = DateTime.Now;
        }

        /// <summary>
        /// Explicitly marks a user as offline upon logout
        /// </summary>
        public static void SetOffline(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return;
            DateTime removed;
            _activeUsers.TryRemove(username.Trim(), out removed);
        }

        /// <summary>
        /// Checks whether a user is currently online within the timeout threshold
        /// </summary>
        public static bool IsUserOnline(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return false;
            DateTime lastActive;
            if (_activeUsers.TryGetValue(username.Trim(), out lastActive))
            {
                if (DateTime.Now - lastActive <= OnlineTimeout)
                {
                    return true;
                }
                else
                {
                    // Clean up timed out entry
                    _activeUsers.TryRemove(username.Trim(), out _);
                }
            }
            return false;
        }
    }
}
