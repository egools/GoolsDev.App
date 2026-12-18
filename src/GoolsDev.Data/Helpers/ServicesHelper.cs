using GoolsDev.Data.Cosmos;
using GoolsDev.Data.Managers;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace GoolsDev.Data.Helpers
{
    public static class ServicesHelper
    {
        public static IServiceCollection AddDataManagers(this IServiceCollection services)
        {
            services.AddSingleton<IPickemDataManager, PickemDataManager>();
            return services;
        }

        public static IServiceCollection AddCosmosServices(this IServiceCollection services, IConfiguration config)
        {
            services
                .AddSingleton<ICosmosNflGames, CosmosNflGames>()
                .AddSingleton<ICosmosPlayerStats, CosmosPlayerStats>()
                .AddSingleton<ICosmosPickemGames, CosmosPickemGames>()
                .AddSingleton<ICosmosFailedEspnCalls, CosmosFailedEspnCalls>()
                .AddSingleton(s =>
                {
                    var section = config.GetSection("CosmosSettings");
                    var endpoint = section["DbEndPoint"];
                    var key = section["DBKey"];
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

            return services;
        }
    }
}
