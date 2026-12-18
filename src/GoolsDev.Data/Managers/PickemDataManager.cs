using EspnDataService;
using GoolsDev.Data.Cosmos;
using GoolsDev.Data.Cosmos.Models;
using GoolsDev.Data.Models;

namespace GoolsDev.Data.Managers
{
    public class PickemDataManager(
        ICosmosPickemGames cosmosPickemGames,
        IEspnNflService espnNflService) : IPickemDataManager
    {
        public async Task<List<PickemGamesDocument>> GetUpdatedGames(
            int year,
            int week,
            bool updateGames = true)
        {
            var games = await cosmosPickemGames.GetPickemGames(year, week);
            var espnResult = await espnNflService.GetNflRegularSeasonGames(year, week);
            var results = new List<PickemGamesDocument>();
            var needsUpdate = false;

            if (espnResult.Success && espnResult.Data is not null)
            {
                var gameResults = espnResult.Data;
                var weekGames = games.Where(g => g.Week == week && g.Year == year);
                foreach (var gameDoc in weekGames)
                {
                    foreach (var kvp in gameDoc.NflGameResults)
                    {
                        var game = kvp.Value;
                        var gameResult =
                            gameResults.FirstOrDefault(g => g.GameId == game.GameId)
                            ?? gameResults.FirstOrDefault(g =>
                                g.HomeTeam.ShortName == game.HomeTeam &&
                                g.AwayTeam.ShortName == game.AwayTeam);

                        if (gameResult != null && !game.Complete)
                        {
                            game.GameId = gameResult.GameId;
                            game.AwayScore = gameResult.AwayTeam.Score;
                            game.HomeScore = gameResult.HomeTeam.Score;
                            game.Complete = gameResult.Status.Complete;
                            game.Status = NflGameHelper.BuildGameStatus(
                                gameResult.Status.Complete,
                                gameResult.Status.Period,
                                gameResult.Status.Clock,
                                gameResult.Status.StartDate);
                            game.Started = false;

                            if (gameResult.Status.Period > 0)
                            {
                                needsUpdate = true;
                                game.Started = true;
                                foreach (var spreadText in game.PickResults.Keys)
                                {
                                    game.PickResults[spreadText] = NflGameHelper.EvaluateSpread(game, spreadText);
                                }
                            }
                        }
                    }
                    results.Add(gameDoc);

                    if (needsUpdate && updateGames)
                    {
                        await cosmosPickemGames.UpsertPickemGames(gameDoc);
                    }
                }
            }

            return results;
        }

        public async Task<(int PassYards, int RushYards, int RecYards, bool GameStarted)> GetPlayerYards(
            string gameId,
            string playerId)
        {
            var espnResult = await espnNflService.GetNflGamePlayerStats(gameId);
            if (!espnResult.Success)
            {
                return default;
            }

            var statline = espnResult.Data?
                .Teams
                .SelectMany(t => t.Players)
                .FirstOrDefault(p => p.PlayerId == playerId)?
                .Statline;

            if(statline is null)
            {
                return default;
            }

            return (statline.PassingYards, statline.RushingYards, statline.ReceivingYards, true);
        }
    }

    public interface IPickemDataManager
    {
        Task<List<PickemGamesDocument>> GetUpdatedGames(int year, int week, bool updateGames = false);
        Task<(int PassYards, int RushYards, int RecYards, bool GameStarted)> GetPlayerYards(string gameId, string playerId);
    }
}
