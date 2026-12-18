using Azure.Storage.Blobs;
using EspnDataService;
using GoolsDev.Data.BlobStorage;
using GoolsDev.Data.Helpers;
using GoolsDev.Functions.FantasyFootball;
using GoolsDev.Functions.FantasyFootball.Models.BigTenSurvivor;
using GoolsDev.Functions.FantasyFootball.Services;
using GoolsDev.Functions.FantasyFootball.Services.GitHub;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using YahooFantasyService;


var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices((context, services) =>
    {
        services.AddOptions<BigTenSurvivorSettings>()
        .Configure<IConfiguration>((settings, configuration) =>
        {
            configuration.GetSection("BigTenSurvivorSettings").Bind(settings);
        });
        services.AddOptions<GoogleSheetsServiceSettings>()
        .Configure<IConfiguration>((settings, configuration) =>
        {
            configuration.GetSection("GoogleSheetsSettings").Bind(settings);
        });
        services.AddOptions<YahooServiceSettings>()
        .Configure<IConfiguration>((settings, configuration) =>
        {
            configuration.GetSection("YahooServiceSettings").Bind(settings);
        });

        services.AddOptions<GitHubCommitHandlerSettings>()
        .Configure<IConfiguration>((settings, configuration) =>
        {
            configuration.GetSection("GitHubSettings").Bind(settings);
        });

        var storageMode = context.Configuration["PickemStorageMode"];
        switch (storageMode.ToLowerInvariant())
        {
            case "local":
                services.AddSingleton<IPickemStorageService, PickemLocalStorageService>();
                break;
            case "blob":
            default:
                services.AddSingleton<IPickemStorageService, PickemBlobService>();
                break;
        }

        services.AddSingleton<IYahooService, YahooService>()
        .AddSingleton<IEspnNflService, EspnNflService>()
        .AddSingleton<IGoogleSheetsService, GoogleSheetsService>()
        .AddSingleton<IBigTenGameDataService, BigTenGameDataService>()
        .AddSingleton<IGitHubCommitHandler, GitHubCommitHandler>()
        .AddSingleton(_ => new BlobServiceClient(context.Configuration["StorageConnectionString"]))
        .AddDataManagers()
        .AddCosmosServices(context.Configuration);
    })
    .Build();

await host.RunAsync();