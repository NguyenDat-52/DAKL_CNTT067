using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Runtime.Caching;

namespace VLXD_PRO.Services
{
    /// <summary>
    /// Bộ nhớ đệm hiệu năng cao (MemoryCache) tối ưu hóa thời gian phản hồi (< 1.5s) và chịu tải >= 500 concurrent users.
    /// Hỗ trợ vô hiệu hóa cache theo tiền tố (prefix) khi tồn kho, giá bán hoặc khuyến mãi thay đổi.
    /// </summary>
    public static class CacheService
    {
        private static readonly ObjectCache Cache = MemoryCache.Default;
        private static readonly ConcurrentDictionary<string, byte> TrackedKeys = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);

        public const string PrefixHome = "home:";
        public const string PrefixProducts = "products:";
        public const string PrefixCategories = "categories:";

        public static T GetOrAdd<T>(string key, Func<T> factory, TimeSpan duration)
        {
            if (string.IsNullOrWhiteSpace(key))
                return factory();

            var cached = Cache.Get(key);
            if (cached is T typed)
            {
                return typed;
            }

            T fresh = factory();
            if (fresh != null)
            {
                var policy = new CacheItemPolicy
                {
                    AbsoluteExpiration = DateTimeOffset.UtcNow.Add(duration)
                };
                Cache.Set(key, fresh, policy);
                TrackedKeys.TryAdd(key, 0);
            }
            return fresh;
        }

        public static void Remove(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            Cache.Remove(key);
            TrackedKeys.TryRemove(key, out _);
        }

        public static void InvalidateByPrefix(string prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix)) return;
            foreach (var key in TrackedKeys.Keys.ToList())
            {
                if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    Cache.Remove(key);
                    TrackedKeys.TryRemove(key, out _);
                }
            }
        }

        public static void InvalidateCatalogCaches()
        {
            InvalidateByPrefix(PrefixHome);
            InvalidateByPrefix(PrefixProducts);
            InvalidateByPrefix(PrefixCategories);
        }
    }
}
