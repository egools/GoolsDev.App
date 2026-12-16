using EspnDataService;
using GoolsDev.Data;
using GoolsDev.Data.BlobStorage;
using GoolsDev.Data.Cosmos;
using GoolsDev.Data.Cosmos.Models;
using GoolsDev.Data.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GoolsDev.Functions.FantasyFootball.Functions;

public class AddUpdatePickemWeek(
    ICosmosPickemGames cosmosPickemGames,
    IPickemBlobService pickemBlobService,
    IEspnNflService espnNflService,
    ILogger<AddUpdatePickemWeek> logger)
{
    [Function("AddUpdatePickemWeek")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Admin, "post")]
        [Microsoft.Azure.Functions.Worker.Http.FromBody] AddPickemWeekRequest request)
    {

        (bool yardageIsValid, IActionResult yardageResult) = await AddUpdateYardageProp(request);
        if (!yardageIsValid)
        {
            return yardageResult;
        }

        (bool gameIsValid, IActionResult gamesResult) = await AddUpdateGames(request);
        if (!gameIsValid)
        {
            return gamesResult;
        }

        return new OkObjectResult("Week updated.");

    }

    private async Task<(bool gameIsValid, IActionResult gamesResult)> AddUpdateGames(AddPickemWeekRequest request)
    {
        var gamesDoc = (await cosmosPickemGames.GetPickemGames(request.Year, request.Week))
                    .FirstOrDefault(g => g.PickWeek == request.PickWeek) ??
                    new PickemGamesDocument
                    {
                        Week = request.Week,
                        PickWeek = request.PickWeek,
                        Year = request.Year
                    };
        var espnResult = await espnNflService.GetNflRegularSeasonGames(request.Year, request.Week);

        if (!espnResult.Success)
        {
            return (
                gameIsValid: false,
                gamesResult: new BadRequestObjectResult("Error fetching games for week."));
        }

        var gameResults = espnResult.Data;
        foreach (var kvp in request.Games)
        {
            if (!NflGameHelper.TryParseMatchup(kvp.Key, out var matchup))
            {
                return (
                    gameIsValid: false,
                    gamesResult: new BadRequestObjectResult($"Invalid matchup: {kvp.Key}"));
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
        return (
            gameIsValid: true,
            gamesResult: null);
    }

    private async Task<(bool yardageIsValid, IActionResult yardageResult)> AddUpdateYardageProp(AddPickemWeekRequest request)
    {
        var allProps = await pickemBlobService.GetProps(request.Year);
        var thisProp = allProps.FirstOrDefault(p => p.PickWeek == request.PickWeek);

        if (thisProp is not null)
        {
            allProps.RemoveAt(allProps.IndexOf(thisProp));
        }

        if (string.IsNullOrEmpty(request.YardageHeader))
            return (
                yardageIsValid: false,
                yardageResult: new BadRequestObjectResult("YardageHeader required for new week data."));

        thisProp = new YardagePropNew
        {
            Week = request.Week,
            PickWeek = request.PickWeek,
            Header = request.YardageHeader,
            HeaderPlayers = request.HeaderPlayers,
            HeaderStatType = request.HeaderStatType
        };
        foreach (var player in request.YardagePlayers)
        {
            if (string.IsNullOrEmpty(player.StatType))
                return (
                    yardageIsValid: false,
                    yardageResult: new BadRequestObjectResult("All players require StatType for new week data."));

            thisProp.Players.Add(new YardagePropPlayerNew
            {
                Name = player.Name,
                StatType = player.StatType,
                Team = player.Team,
                Game = player.Game,
                PassingYards = player.PassingYards,
                RushingYards = player.RushingYards,
                ReceivingYards = player.ReceivingYards
            });
        }

        allProps.Add(thisProp);
        await pickemBlobService.UploadAsync($"pickem/{request.Year}/props.json", allProps);
        return (
            yardageIsValid: true,
            yardageResult: null);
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
    string Name,
    string StatType,
    string Game,
    string Team,
    int? PassingYards,
    int? RushingYards,
    int? ReceivingYards);