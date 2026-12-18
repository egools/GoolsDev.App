using GoolsDev.Data.Models;

namespace GoolsDev.Data.BlobStorage;

public interface IPickemStorageService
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