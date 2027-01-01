using EspnDataService;
using GoolsDev.Data;
using GoolsDev.Data.BlobStorage;
using GoolsDev.Data.Cosmos;
using GoolsDev.Data.Cosmos.Models;
using GoolsDev.Data.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GoolsDev.Functions.FantasyFootball.Functions.Pickem;

public class AddUpdatePickemWeek(
    ICosmosPickemGames cosmosPickemGames,
    IPickemStorageService pickemBlobService,
    IEspnNflService espnNflService,
    ILogger<AddUpdatePickemWeek> logger)
{
    [Function("AddUpdatePickemWeek")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Admin, "post")]
        HttpRequest req,
        [Microsoft.Azure.Functions.Worker.Http.FromBody] AddPickemWeekRequest request)
    {
        var metadata = await pickemBlobService.GetMetaDataAsync(request.Year);
        metadata.CurrentWeek = request.Week;
        await pickemBlobService.UploadMetaDataAsync(request.Year, metadata);

        var espnResult = await espnNflService.GetNflRegularSeasonGames(request.Year, request.Week);
        if (!espnResult.Success)
        {
            return new BadRequestObjectResult("Error fetching games for week.");
        }
        var gameResults = espnResult.Data;

        await AddUpdateGames(request, gameResults);

        var (valid, message) = ValidateRequest(request);
        if (!valid)
        {
            return new BadRequestObjectResult(message);
        }

        await AddUpdateYardageProp(request, gameResults);

        return new OkObjectResult("Week updated.");
    }

    private async Task AddUpdateGames(AddPickemWeekRequest request, IEnumerable<NflGame> gameResults)
    {
        var gamesDoc = (await cosmosPickemGames.GetPickemGames(request.Year, request.Week))
                    .FirstOrDefault(g => g.PickWeek == request.PickWeek) ??
                    new PickemGamesDocument
                    {
                        Week = request.Week,
                        PickWeek = request.PickWeek,
                        Year = request.Year
                    };

        foreach (var kvp in request.Games)
        {
            var _ = NflGameHelper.TryParseMatchup(kvp.Key, out var matchup);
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
                game.PickResults.TryAdd(spread, "pending");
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
            gamesDoc.NflGameResults.TryAdd(kvp.Key, game);
        }

        await cosmosPickemGames.UpsertPickemGames(gamesDoc);
    }

    private async Task AddUpdateYardageProp(AddPickemWeekRequest request, IEnumerable<NflGame> games)
    {
        var allProps = await pickemBlobService.GetPropsAsync(request.Year);
        var thisProp = allProps.FirstOrDefault(p => p.PickWeek == request.PickWeek);

        if (thisProp is not null)
        {
            allProps.RemoveAt(allProps.IndexOf(thisProp));
        }

        thisProp = new YardageProp
        {
            Week = request.Week,
            PickWeek = request.PickWeek,
            Header = request.YardageHeader,
            HeaderPlayers = request.HeaderPlayers,
            HeaderStatType = request.HeaderStatType
        };
        foreach (var player in request.YardagePlayers)
        {
            var gameId = games.FirstOrDefault(g =>
                g.HomeTeam.ShortName == player.Team ||
                g.AwayTeam.ShortName == player.Team)
                .GameId;
            thisProp.Players.Add(new YardagePropPlayer
            {
                PlayerId = player.PlayerId,
                Name = player.Name,
                StatType = player.StatType,
                Team = player.Team,
                Game = player.Game,
                GameId = gameId,
                PassingYards = player.PassingYards,
                RushingYards = player.RushingYards,
                ReceivingYards = player.ReceivingYards
            });
        }

        allProps.Add(thisProp);
        await pickemBlobService.UploadPropsAsync(request.Year, allProps);
    }

    private static (bool valid, string message) ValidateRequest(AddPickemWeekRequest request)
    {
        foreach (var kvp in request.Games)
        {
            if (!NflGameHelper.TryParseMatchup(kvp.Key, out var matchup))
            {
                return (false, $"Invalid matchup: {kvp.Key}");
            }
        }

        if (string.IsNullOrEmpty(request.YardageHeader))
            return (false, "YardageHeader required for new week data.");

        if (request.YardagePlayers.Any(p => string.IsNullOrEmpty(p.StatType)))
            return (false, "All players require StatType for new week data.");

        return (true, string.Empty);
    }
}

public record AddPickemWeekRequest(
    int Week,
    string PickWeek,
    int Year,
    Dictionary<string, string[]> Games,
    string YardageHeader,
    string HeaderPlayers,
    string HeaderStatType,
    List<AddPickemWeekRequestPlayer> YardagePlayers);

public record AddPickemWeekRequestPlayer(
    string PlayerId,
    string Name,
    string StatType,
    string Team,
    string Game,
    int? PassingYards,
    int? RushingYards,
    int? ReceivingYards);