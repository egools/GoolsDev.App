using Microsoft.Azure.Cosmos;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GoolsDev.App.Services.Cosmos
{
    public class CosmosPickemGames(CosmosClient cosmosClient) : ICosmosPickemGames
    {
        private readonly Container _pickemContainer = cosmosClient.GetContainer("cosmos-bmgc-goolsdev", "pickem-games");

        public async Task<List<PickemGamesDocument>> GetPickemGames(int year, int week)
        {
            var query = new QueryDefinition(
                "select * from games g where g.year = @Year and g.week = @Week")
                .WithParameter("@Year", year)
                .WithParameter("@Week", week);
            var requestOptions = new QueryRequestOptions()
            {
                PartitionKey = new PartitionKey(year),
                MaxItemCount = 16
            };

            var games = new List<PickemGamesDocument>();
            using var resultSet = _pickemContainer.GetItemQueryIterator<PickemGamesDocument>(query, requestOptions: requestOptions);
            while (resultSet.HasMoreResults)
            {
                var response = await resultSet.ReadNextAsync();
                games.AddRange([.. response]);
            }
            return games;
        }

        public async Task<ItemResponse<PickemGamesDocument>> UpsertPickemGames(PickemGamesDocument gamesDoc)
        {
            return await _pickemContainer.UpsertItemAsync(gamesDoc, new PartitionKey(gamesDoc.Year));
        }
    }

    public interface ICosmosPickemGames
    {
        Task<List<PickemGamesDocument>> GetPickemGames(int year, int week);
        Task<ItemResponse<PickemGamesDocument>> UpsertPickemGames(PickemGamesDocument gamesDoc);
    }
}
