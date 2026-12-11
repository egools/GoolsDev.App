using EspnDataService;
using GoolsDev.Data.Cosmos;
using GoolsDev.Functions.FantasyFootball;
using GoolsDev.Functions.FantasyFootball.Models.BigTenSurvivor;
using GoolsDev.Functions.FantasyFootball.Services;
using GoolsDev.Functions.FantasyFootball.Services.GitHub;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Text.Json;
using YahooFantasyService;


var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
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

        services.AddSingleton<IYahooService, YahooService>()
        .AddSingleton<IEspnNflService, EspnNflService>()
        .AddSingleton<IGoogleSheetsService, GoogleSheetsService>()
        .AddSingleton<IBigTenGameDataService, BigTenGameDataService>()
        .AddSingleton<IGitHubCommitHandler, GitHubCommitHandler>()
        .AddSingleton<ICosmosNflGames, CosmosNflGames>()
        .AddSingleton<ICosmosPlayerStats, CosmosPlayerStats>()
        .AddSingleton<ICosmosPickemGames, CosmosPickemGames>()
        .AddSingleton<ICosmosFailedEspnCalls, CosmosFailedEspnCalls>()
        .AddSingleton(s =>
        {
            var endpoint = Environment.GetEnvironmentVariable("CosmosDbEndPoint");
            var key = Environment.GetEnvironmentVariable("CosmosDbKey");
            return new CosmosClient(endpoint, key,
            new CosmosClientOptions
            {
                UseSystemTextJsonSerializerWithOptions = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DictionaryKeyPolicy = null
                }
            });
        });
    })
    .Build();

await host.RunAsync();