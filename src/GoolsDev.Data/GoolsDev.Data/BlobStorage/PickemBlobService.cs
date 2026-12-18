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
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<Dictionary<string, List<ParlayPick>>> GetParlaysAsync(int year) => await GetAsync<Dictionary<string, List<ParlayPick>>>($"pickem/{year}/parlays.json");
    public async Task<List<WeekPicks>> GetPicksAsync(int year) => await GetAsync<List<WeekPicks>>($"pickem/{year}/picks.json");
    public async Task<List<YardageProp>> GetPropsAsync(int year) => await GetAsync<List<YardageProp>>($"pickem/{year}/props.json");
    public async Task<PickemMetaData> GetMetaDataAsync(int year) => await GetAsync<PickemMetaData>($"pickem/{year}/meta_data.json");

    public async Task UploadParlaysAsync(int year, Dictionary<string, List<ParlayPick>> parlays) => await UploadAsync($"pickem/{year}/parlays.json", parlays);
    public async Task UploadPicksAsync(int year, List<WeekPicks> picks) => await UploadAsync($"pickem/{year}/picks.json", picks);
    public async Task UploadPropsAsync(int year, List<YardageProp> props) => await UploadAsync($"pickem/{year}/props.json", props);
    public async Task UploadMetaDataAsync(int year, PickemMetaData metadata) => await UploadAsync($"pickem/{year}/meta_data.json", metadata);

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
    Task<Dictionary<string, List<ParlayPick>>> GetParlaysAsync(int year);
    Task<PickemMetaData> GetMetaDataAsync(int year);
    Task<List<WeekPicks>> GetPicksAsync(int year);
    Task<List<YardageProp>> GetPropsAsync(int year);
    Task UploadParlaysAsync(int year, Dictionary<string, List<ParlayPick>> parlays);
    Task UploadPicksAsync(int year, List<WeekPicks> picks);
    Task UploadPropsAsync(int year, List<YardageProp> props);
    Task UploadMetaDataAsync(int year, PickemMetaData metadata);
    Task<T?> GetAsync<T>(string blobName);
    Task<string> GetRawAsync(string blobName);
    Task UploadAsync<T>(string blobName, T value, CancellationToken ct = default);
    Task UploadRawAsync(string blobName, string json, CancellationToken ct = default);
}