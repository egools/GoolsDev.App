using GoolsDev.Data.Cosmos.Models;
using Microsoft.Azure.Cosmos;

namespace GoolsDev.Data.Cosmos
{
    public class CosmosNflGames(CosmosClient cosmosClient) : ICosmosNflGames
    {
        private readonly Container _gamesContainer = cosmosClient.GetContainer("cosmos-bmgc-goolsdev", "nfl-games");

        public async Task<List<NflGameDocument>> GetNflGames(int year, int seasonType, int week)
        {
            var weekId = CreateWeekId(year, seasonType, week);
            var query = new QueryDefinition(
                "select * from games g where g.weekId = @WeekId")
                .WithParameter("@WeekId", weekId);
            var requestOptions = new QueryRequestOptions()
            {
                PartitionKey = new PartitionKey(weekId),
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
                games.AddRange([.. response]);
            }
            return games;
        }

        public async Task<ItemResponse<NflGameDocument>> UpsertGame(NflGameDocument gameDoc)
        {
            return await _gamesContainer.UpsertItemAsync(gameDoc, new PartitionKey(gameDoc.WeekId));
        }


        public static string CreateWeekId(int year, int seasonType, int week) => $"{year}.{seasonType}.{week}";
    }

    public interface ICosmosNflGames
    {
        Task<List<NflGameDocument>> GetNflGames(int year);
        Task<List<NflGameDocument>> GetNflGames(int year, int seasonType, int week);
        Task<ItemResponse<NflGameDocument>> UpsertGame(NflGameDocument gameDoc);
        string CreateWeekId(int year, int seasonType, int week) => $"{year}.{seasonType}.{week}";
    }
}