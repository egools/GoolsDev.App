using GoolsDev.Data.BlobStorage;
using GoolsDev.Data.Cosmos;
using GoolsDev.Data.Managers;
using GoolsDev.Data.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace GoolsDev.Functions.FantasyFootball.Functions;

public class ScorePickemWeek(
    IPickemBlobService pickemBlobService,
    IPickemDataManager pickemDataManager,
    ILogger<ScorePickemWeek> logger)
{
    [Function("ScorePickemWeek")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Admin, "post")]
        [Microsoft.Azure.Functions.Worker.Http.FromBody] ScorePickemWeekRequest request)
    {
        var metadata = await pickemBlobService.GetPickemMetaData(request.Year);
        if (!metadata.Weeks.Contains(request.PickWeek))
        {
            metadata.Weeks.Add(request.PickWeek);
        }

        // yardage props
        var allProps = await pickemBlobService.GetProps(request.Year);
        var prop = allProps.FirstOrDefault(p => p.PickWeek == request.PickWeek);
        if (prop is null)
            return new BadRequestObjectResult("Prop for pick week not found.");

        prop.ActualYards = prop.Players.Sum(CalculateActualYards);

        foreach (var kvp in prop.Guesses)
        {
            var miss = Math.Abs(prop.ActualYards.Value - kvp.Value);
            if (miss == prop.ClosestMiss)
            {
                prop.Winners.Add(kvp.Key);
            }
            else if (miss < prop.ClosestMiss)
            {
                prop.ClosestMiss = miss;
                prop.Winners = [kvp.Key];
            }
        }

        // pickem
        var gameDocs = await pickemDataManager.GetCurrentGames(request.Year, request.Week, true);
        var gameDoc = gameDocs.FirstOrDefault(g => g.PickWeek == request.PickWeek);
        if (gameDoc is null)
            return new BadRequestObjectResult("Games for pick week not found.");

        if (gameDoc.NflGameResults.Any(g => !g.Value.Complete))
            return new BadRequestObjectResult("Some games for pick week not yet complete.");

        var allPicks = await pickemBlobService.GetPicksNew(request.Year);
        var picks = allPicks.Where(p => p.PickWeek == request.PickWeek);
        if (!picks.Any())
            return new BadRequestObjectResult("Picks for pick week not found.");

        var correctPicksKey = gameDoc
            .NflGameResults
            .Values
            .SelectMany(g => g.PickResults
                .Where(p => p.Value == "win")
                .Select(p => p.Key))
            .ToHashSet();

        foreach (var pick in picks)
        {
            pick.PropPoints = prop.Winners.Contains(pick.Picker) ? 2 : 0;
            var correctPicks = pick.NflPicks.Where(p => correctPicksKey.Contains(p.Value));
            pick.KeyPickCorrect = correctPicks.Any(p => p.Key == pick.KeyPick);
            pick.GamePoints = correctPicks.Count() + (pick.KeyPickCorrect ? 1 : 0);
            pick.WeekTotal = pick.GamePoints + pick.PropPoints;
        }

        await pickemBlobService.UploadAsync($"pickem/{request.Year}/meta_data.json", metadata);
        await pickemBlobService.UploadAsync($"pickem/{request.Year}/props.json", allProps);
        await pickemBlobService.UploadAsync($"pickem/{request.Year}/picks_new.json", allPicks);

        return new OkObjectResult($"Week {request.PickWeek} Scored.");
    }

    private static int CalculateActualYards(YardagePropPlayerNew player)
    {
        return player.StatType switch
        {
            "rush+rec" => (player.RushingYards ?? 0) + (player.ReceivingYards ?? 0),
            "rec" => (player.ReceivingYards ?? 0),
            "pass yds" => (player.PassingYards ?? 0),
            "pass+rush" => (player.PassingYards ?? 0) + (player.RushingYards ?? 0),
            _ => 0
        };
    }
}

public record ScorePickemWeekRequest(
    int Year,
    int Week,
    string PickWeek);