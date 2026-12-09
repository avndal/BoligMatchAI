using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace BoligLibary.Scraping
{
    /// <summary>
    /// Provides a small in-memory cache with optional JSON file persistence for scrape results.
    /// </summary>
    internal sealed class ScrapeCache
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = false
        };

        private readonly object _sync = new();
        private readonly Dictionary<string, ScrapeCacheEntry> _entries;
        private readonly string? _filePath;
        private readonly TimeSpan _ttl;
        private readonly int _maxEntries;

        /// <summary>
        /// Creates a cache backed by the provided file path, time-to-live, and size limit.
        /// </summary>
        public ScrapeCache(string? filePath, TimeSpan ttl, int maxEntries)
        {
            _filePath = string.IsNullOrWhiteSpace(filePath) ? null : filePath;
            _ttl = ttl;
            _maxEntries = maxEntries > 0 ? maxEntries : int.MaxValue;
            _entries = new Dictionary<string, ScrapeCacheEntry>(StringComparer.OrdinalIgnoreCase);
            Load();
        }

        /// <summary>
        /// Attempts to retrieve a cached value for the given key.
        /// </summary>
        public bool TryGet<T>(string key, out T? value)
        {
            value = default;

            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            lock (_sync)
            {
                if (!_entries.TryGetValue(key, out var entry))
                {
                    return false;
                }

                if (IsExpired(entry))
                {
                    _entries.Remove(key);
                    SaveUnsafe();
                    return false;
                }

                try
                {
                    value = JsonSerializer.Deserialize<T>(entry.PayloadJson, JsonOptions);
                    if (value is null)
                    {
                        _entries.Remove(key);
                        SaveUnsafe();
                        return false;
                    }

                    return true;
                }
                catch
                {
                    _entries.Remove(key);
                    SaveUnsafe();
                    return false;
                }
            }
        }

        /// <summary>
        /// Stores a value in the cache under the given key.
        /// </summary>
        public void Set<T>(string key, T value)
        {
            if (string.IsNullOrWhiteSpace(key) || value is null)
            {
                return;
            }

            var payload = JsonSerializer.Serialize(value, JsonOptions);

            lock (_sync)
            {
                _entries[key] = new ScrapeCacheEntry
                {
                    CachedAtUtc = DateTimeOffset.UtcNow,
                    PayloadJson = payload
                };

                TrimUnsafe();
                SaveUnsafe();
            }
        }

        private void Load()
        {
            if (_filePath == null)
            {
                return;
            }

            try
            {
                if (!File.Exists(_filePath))
                {
                    return;
                }

                var json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return;
                }

                var data = JsonSerializer.Deserialize<Dictionary<string, ScrapeCacheEntry>>(json, JsonOptions);
                if (data == null || data.Count == 0)
                {
                    return;
                }

                foreach (var pair in data)
                {
                    if (!string.IsNullOrWhiteSpace(pair.Key) && pair.Value != null)
                    {
                        _entries[pair.Key] = pair.Value;
                    }
                }

                TrimUnsafe();
                SaveUnsafe();
            }
            catch
            {
                // ignored
            }
        }

        private void SaveUnsafe()
        {
            if (_filePath == null)
            {
                return;
            }

            try
            {
                var directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(_entries, JsonOptions);
                File.WriteAllText(_filePath, json);
            }
            catch
            {
                // ignored
            }
        }

        private void TrimUnsafe()
        {
            RemoveExpiredUnsafe();

            if (_entries.Count <= _maxEntries)
            {
                return;
            }

            var toRemove = _entries
                .OrderBy(pair => pair.Value.CachedAtUtc)
                .Take(_entries.Count - _maxEntries)
                .Select(pair => pair.Key)
                .ToList();

            foreach (var key in toRemove)
            {
                _entries.Remove(key);
            }
        }

        private void RemoveExpiredUnsafe()
        {
            if (_ttl <= TimeSpan.Zero || _entries.Count == 0)
            {
                return;
            }

            var now = DateTimeOffset.UtcNow;
            var expired = _entries
                .Where(pair => now - pair.Value.CachedAtUtc > _ttl)
                .Select(pair => pair.Key)
                .ToList();

            foreach (var key in expired)
            {
                _entries.Remove(key);
            }
        }

        private bool IsExpired(ScrapeCacheEntry entry)
        {
            if (_ttl <= TimeSpan.Zero)
            {
                return false;
            }

            return DateTimeOffset.UtcNow - entry.CachedAtUtc > _ttl;
        }
    }

    /// <summary>
    /// Represents a cached entry with timestamp metadata and a serialized payload.
    /// </summary>
    internal sealed class ScrapeCacheEntry
    {
        /// <summary>
        /// Creates an empty cache entry.
        /// </summary>
        public ScrapeCacheEntry()
        {
        }

        /// <summary>
        /// Gets or sets when the entry was cached (UTC).
        /// </summary>
        public DateTimeOffset CachedAtUtc { get; set; }

        /// <summary>
        /// Gets or sets the serialized JSON payload for the entry.
        /// </summary>
        public string PayloadJson { get; set; } = string.Empty;
    }
}
