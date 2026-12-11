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
        [Microsoft.Azure.Functions.Worker.Http.FromBody] AddPickemWeekRequest request)
    {
        var gamesDoc = (await cosmosPickemGames.GetPickemGames(request.Year, request.Week))
            .FirstOrDefault(g => g.PickWeek == request.PickWeek) ??
            new PickemGamesDocument
            {
                Week = request.Week,
                PickWeek = request.PickWeek,
                Year = request.Year
            };

        if (gamesDoc.YardagePropResults is null)
        {
            if (string.IsNullOrEmpty(request.YardageHeader))
                return new BadRequestObjectResult("YardageHeader required for new week data.");
            if (string.IsNullOrEmpty(request.YardageStatType))
                return new BadRequestObjectResult("YardageStatType required for new week data.");

            gamesDoc.YardagePropResults = new YardagePropResults
            {
                Header = request.YardageHeader,
                StatType = request.YardageStatType,
                Game = request.YardageGame
            };
        }
        else
        {
            gamesDoc.YardagePropResults.Header = request.YardageHeader ?? gamesDoc.YardagePropResults.Header;
            gamesDoc.YardagePropResults.StatType = request.YardageStatType ?? gamesDoc.YardagePropResults.StatType;
            gamesDoc.YardagePropResults.Game = request.YardageGame ?? gamesDoc.YardagePropResults.Game;
        }
        foreach (var player in request.YardagePlayers)
        {
            if (!gamesDoc.YardagePropResults.Players.Any(p => p.Name == player))
            {
                gamesDoc.YardagePropResults.Players.Add(new YardagePropPlayer
                {
                    Name = player,
                    Team = request.YardageTeam
                });
            }
        }

        var espnResult = await espnNflService.GetNflRegularSeasonGames(request.Year, request.Week);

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

            if (!gamesDoc.NflGameResults.TryGetValue(kvp.Key, out var game))
            {
                gamesDoc.Games.Add(kvp.Key);
                game = new NflGamePickemResults
                {
                    HomeTeam = matchup.Home,
                    AwayTeam = matchup.Away
                };
            }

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
                game.Status = NflGameHelper.BuildGameStatus(
                    gameResult.Status.Complete,
                    gameResult.Status.Period,
                    gameResult.Status.Clock,
                    gameResult.Status.StartDate);
                game.Started = false;

                if (gameResult.Status.Period > 0)
                {
                    game.Started = true;
                    foreach (var spreadText in game.PickResults.Keys)
                    {
                        game.PickResults[spreadText] = NflGameHelper.EvaluateSpread(game, spreadText);
                    }
                }
            }
            gamesDoc.NflGameResults.Add(kvp.Key, game);
        }

        await cosmosPickemGames.UpsertPickemGames(gamesDoc);

        //init/update picks blob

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