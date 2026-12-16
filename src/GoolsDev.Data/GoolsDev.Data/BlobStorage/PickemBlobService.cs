using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using GoolsDev.Data.Models;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;
using System.Text.Json;

namespace GoolsDev.Data.BlobStorage;

public class PickemBlobService(BlobServiceClient client, IMemoryCache cache) : IPickemBlobService
{
    private readonly BlobContainerClient _container = client.GetBlobContainerClient("bmgc");
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<Dictionary<string, List<ParlayPick>>> GetParlays(int year) => await GetAsync<Dictionary<string, List<ParlayPick>>>($"pickem/{year}/parlays.json");
    public async Task<Dictionary<string, List<Pick>>> GetPicks(int year) => await GetAsync<Dictionary<string, List<Pick>>>($"pickem/{year}/picks.json");
    public async Task<PickemScoreboard> GetScoreboard(int year) => await GetAsync<PickemScoreboard>($"pickem/{year}/scores.json");
    public async Task<List<PickNew>> GetPicksNew(int year) => await GetAsync<List<PickNew>>($"pickem/{year}/picks_new.json");
    public async Task<List<YardagePropNew>> GetProps(int year) => await GetAsync<List<YardagePropNew>>($"pickem/{year}/props.json");
    public async Task<PickemMetaData> GetPickemMetaData(int year) => await GetAsync<PickemMetaData>($"pickem/{year}/meta_data.json");

    public async Task<T?> GetAsync<T>(string blobName)
    {
        if (cache.TryGetValue(blobName, out T? cached))
            return cached;

        var gate = _locks.GetOrAdd(blobName, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync();
        try
        {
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

    public async Task UploadAsync<T>(string blobName, T value, CancellationToken ct = default)
    {
        var content = BinaryData.FromObjectAsJson(value, _jsonOptions);
        await UploadBlobAsync(blobName, content, ct);
    }

    public async Task UploadRawAsync(string blobName, string json, CancellationToken ct = default)
    {
        using (JsonDocument.Parse(json)) { }

        await UploadBlobAsync(blobName, BinaryData.FromString(json), ct);
    }

    private async Task UploadBlobAsync(string blobName, BinaryData content, CancellationToken ct)
    {
        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = "application/json" }
        };

        await _container.GetBlobClient(blobName).UploadAsync(content, options, ct);

        cache.Remove(blobName);
        cache.Remove($"raw:{blobName}");
    }
}

public interface IPickemBlobService
{
    Task<T?> GetAsync<T>(string blobName);
    Task<Dictionary<string, List<ParlayPick>>> GetParlays(int year);
    Task<PickemMetaData> GetPickemMetaData(int year);
    Task<Dictionary<string, List<Pick>>> GetPicks(int year);
    Task<List<PickNew>> GetPicksNew(int year);
    Task<List<YardagePropNew>> GetProps(int year);
    Task<string> GetRawAsync(string blobName);
    Task<PickemScoreboard> GetScoreboard(int year);
    Task UploadAsync<T>(string blobName, T value, CancellationToken ct = default);
    Task UploadRawAsync(string blobName, string json, CancellationToken ct = default);
}