using GoolsDev.Data.Models;
using Microsoft.Extensions.Hosting;
using System.Text.Json;

namespace GoolsDev.Data.BlobStorage
{
    public class PickemLocalStorageService(IHostEnvironment env) : IPickemStorageService
    {
        private readonly string _rootDataPath = Path.Combine(env.ContentRootPath, "Data", "Pickem");
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public async Task<Dictionary<string, List<ParlayPick>>> GetParlaysAsync(int year) => GetDataFile<Dictionary<string, List<ParlayPick>>>(year.ToString(), "parlays.json");
        public async Task<List<WeekPicks>> GetPicksAsync(int year) => GetDataFile<List<WeekPicks>>(year.ToString(), "picks.json");
        public async Task<List<YardageProp>> GetPropsAsync(int year) => GetDataFile<List<YardageProp>>(year.ToString(), "props.json");
        public async Task<PickemMetaData> GetMetaDataAsync(int year) => GetDataFile<PickemMetaData>(year.ToString(), "meta_data.json");

        public async Task UploadParlaysAsync(int year, Dictionary<string, List<ParlayPick>> parlays) => await UploadAsync($"/{year}/parlays.json", parlays);
        public async Task UploadPicksAsync(int year, List<WeekPicks> picks) => await UploadAsync($"/{year}/picks.json", picks);
        public async Task UploadPropsAsync(int year, List<YardageProp> props) => await UploadAsync($"/{year}/props.json", props);
        public async Task UploadMetaDataAsync(int year, PickemMetaData metadata) => await UploadAsync($"/{year}/meta_data.json", metadata);

        public async Task<T?> GetAsync<T>(string blobName)
        {
            throw new NotImplementedException();
        }

        public async Task<string> GetRawAsync(string blobName)
        {
            throw new NotImplementedException();
        }

        public async Task UploadAsync<T>(string blobName, T value, CancellationToken ct = default)
        {
            return;
        }

        public async Task UploadRawAsync(string blobName, string json, CancellationToken ct = default)
        {
            return;
        }

        private T? GetDataFile<T>(string year, string fileName)
        {
            var filePath = Path.Combine(_rootDataPath, year, fileName);
            
            var fileText = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<T>(fileText, _jsonOptions);
        }
    }
}
