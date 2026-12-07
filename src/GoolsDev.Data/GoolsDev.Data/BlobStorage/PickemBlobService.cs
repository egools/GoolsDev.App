using Azure.Storage.Blobs;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;
using System.Text.Json;

namespace GoolsDev.Data.BlobStorage
{
    public class PickemBlobService(BlobServiceClient client, IMemoryCache cache)
    {
        private readonly BlobContainerClient _container = client.GetBlobContainerClient("bmgc");
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public async Task<T?> GetAsync<T>(string blobName)
        {
            if (cache.TryGetValue(blobName, out T? cached))
                return cached;

            var gate = _locks.GetOrAdd(blobName, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync();
            try
            {
                // Re-check: another request may have filled the cache while we waited
                if (cache.TryGetValue(blobName, out cached))
                    return cached;

                var response = await _container.GetBlobClient(blobName).DownloadContentAsync();
                var value = response.Value.Content.ToObjectFromJson<T>(_jsonOptions);

                cache.Set(blobName, value, TimeSpan.FromHours(6));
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

            if (cache.TryGetValue(key, out string? cached) && cached is not null)
                return cached;

            var gate = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync();
            try
            {
                if (cache.TryGetValue(key, out cached) && cached is not null)
                    return cached;

                var response = await _container.GetBlobClient(blobName).DownloadContentAsync();
                var value = response.Value.Content.ToString(); // BinaryData -> UTF-8 string

                cache.Set(key, value, TimeSpan.FromHours(6));
                return value;
            }
            finally
            {
                gate.Release();
            }
        }
    }
}