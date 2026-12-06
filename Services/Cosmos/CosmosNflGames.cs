using Microsoft.Azure.Cosmos;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GoolsDev.App.Services.Cosmos
{
    public class CosmosNflGames(CosmosClient cosmosClient) : ICosmosNflGames
    {
        private readonly Container _gamesContainer = cosmosClient.GetContainer("cosmos-bmgc-goolsdev", "nfl-games");

        public async Task<List<NflGameDocument>> GetNflGames(int year)
        {
            var query = new QueryDefinition(
                "select * from games g where g.year = @Year")
                .WithParameter("@Year", year);
            var requestOptions = new QueryRequestOptions()
            {
                MaxItemCount = 16
            };

            var games = new List<NflGameDocument>();
            using var resultSet = _gamesContainer.GetItemQueryIterator<NflGameDocument>(query, requestOptions: requestOptions);
            while (resultSet.HasMoreResults)
            {
                var response = await resultSet.ReadNextAsync();
                games.AddRange(response.ToList());
            }
            return games;
        }
    }

    public interface ICosmosNflGames
    {
        Task<List<NflGameDocument>> GetNflGames(int year);
    }
}
