using EspnDataService;
using GoolsDev.Data;
using GoolsDev.Data.Cosmos;
using GoolsDev.Data.Cosmos.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GoolsDev.Functions.FantasyFootball.Functions;

public class AddPickemWeek(
    ICosmosPickemGames cosmosPickemGames,
    IEspnNflService espnNflService,
    ILogger<AddPickemWeek> logger)
{
    private readonly ILogger<AddPickemWeek> _logger = logger;

    [Function("AddPickemWeek")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Admin, "post")]
        HttpRequest req,
        [FromBody] AddPickemWeekRequest request)
    {
        var doc = new PickemGamesDocument
        {
            Week = request.Week,
            PickWeek = request.PickWeek,
            Year = request.Year,
            Games = [.. request.Games.Keys],
            YardagePropResults = new YardagePropResults
            {
                Header = request.YardageHeader,
                StatType = request.YardageStatType,
                Game = request.YardageGame,
            }
        };

        var espnResult = await espnNflService.GetNflRegularSeasonGames(request.Year, request.Week);
        var needsUpdate = false;

        if (!espnResult.Success)
        {
            return new BadRequestObjectResult("Error fetching games for week.");
        }

        var gameResults = espnResult.Data;
        foreach (var kvp in request.Games)
        {
            if (!NflGameHelper.TryParseMatchup(kvp.Key, out var matchup))
            {
                return new BadRequestObjectResult($"Invalid matchup: {kvp.Key}");
            }

            var game = new NflGamePickemResults
            {
                HomeTeam = matchup.Home,
                AwayTeam = matchup.Away
            };
            foreach (var spread in kvp.Value)
            {
                game.PickResults.Add(spread, "pending");
            }

            var gameResult = gameResults.FirstOrDefault(g =>
                g.HomeTeam.ShortName == game.HomeTeam &&
                g.AwayTeam.ShortName == game.AwayTeam);


            if (gameResult != null && !game.Complete)
            {
                game.GameId = gameResult.GameId;
                game.AwayScore = gameResult.AwayTeam.Score;
                game.HomeScore = gameResult.HomeTeam.Score;
                game.Complete = gameResult.Status.Complete;
                game.Status = NflGameHelper.GetGameStatus(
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
            doc.NflGameResults.Add(kvp.Key, game);
        }

        if (needsUpdate)
        {
            await cosmosPickemGames.UpsertPickemGames(doc);
        }

        return new OkResult();

    }
}

public record AddPickemWeekRequest(
    int Week,
    string PickWeek,
    int Year,
    Dictionary<string, string[]> Games,
    string YardageHeader,
    string YardageStatType,
    string[] YardagePlayers,
    string YardageTeam,
    string YardageGame);