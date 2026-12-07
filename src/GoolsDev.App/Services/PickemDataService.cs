using Azure.Storage.Blobs;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GoolsDev.App.Services
{
    public class PickemDataService
    {
        private readonly BlobContainerClient _container;
        private readonly IMemoryCache _cache;
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public PickemDataService(BlobServiceClient client, IMemoryCache cache)
        {
            _container = client.GetBlobContainerClient("bmgc");
            _cache = cache;
        }

        public async Task<T?> GetAsync<T>(string blobName)
        {
            if (_cache.TryGetValue(blobName, out T? cached))
                return cached;

            var gate = _locks.GetOrAdd(blobName, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync();
            try
            {
                // Re-check: another request may have filled the cache while we waited
                if (_cache.TryGetValue(blobName, out cached))
                    return cached;

                var response = await _container.GetBlobClient(blobName).DownloadContentAsync();
                var value = response.Value.Content.ToObjectFromJson<T>(_jsonOptions);

                _cache.Set(blobName, value, TimeSpan.FromHours(6));
                return value;
            }
            finally
            {
                gate.Release();
            }
        }

        public async Task<string> GetRawAsync(string blobName)
        {
            var key = $"raw:{blobName}";

            if (_cache.TryGetValue(key, out string? cached) && cached is not null)
                return cached;

            var gate = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync();
            try
            {
                if (_cache.TryGetValue(key, out cached) && cached is not null)
                    return cached;

                var response = await _container.GetBlobClient(blobName).DownloadContentAsync();
                var value = response.Value.Content.ToString(); // BinaryData -> UTF-8 string

                _cache.Set(key, value, TimeSpan.FromHours(6));
                return value;
            }
            finally
            {
                gate.Release();
            }
        }
    }
}