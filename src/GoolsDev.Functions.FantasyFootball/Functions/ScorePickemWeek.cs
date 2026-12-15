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
    ICosmosPickemGames cosmosPickemGames,
    IPickemDataManager pickemDataManager,
    ILogger<ScorePickemWeek> logger)
{
    private readonly ILogger<ScorePickemWeek> _logger = logger;

    [Function("ScorePickemWeek")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Admin, "post")]
        [Microsoft.Azure.Functions.Worker.Http.FromBody] ScorePickemWeekRequest request)
    {
        var gameDocs = await pickemDataManager.GetCurrentGames(request.Year, request.Week, true);
        var chartData = await pickemBlobService.GetChartData(request.Year);
        var scoreboard = await pickemBlobService.GetScoreboard(request.Year);
        var allPicks = await pickemBlobService.GetPicks(request.Year);

        foreach (var gameDoc in gameDocs)
        {   
            var actualYards = CalculateActualYards(gameDoc.YardagePropResults.StatType, request);
            var propResult = new PropResult
            {
                Prop = gameDoc.YardagePropResults.Header,
                ActualYardage = actualYards,
                ClosestMiss = int.MaxValue,
                Winners = [],
                Guesses = []
            };

            foreach (var picker in scoreboard.Pickers)
            {
                var picks = allPicks[picker].FirstOrDefault(p => p.Week == gameDoc.PickWeek);
                var missed = picks == null;
                var correct = 0;
                var keyPickCorrect = false;

                foreach (var kvp in picks?.NflPicks)
                {
                    if (gameDoc.NflGameResults[kvp.Key].PickResults[kvp.Value] == "win")
                    {
                        correct++;
                        if (picks.KeyPick == kvp.Key)
                        {
                            keyPickCorrect = true;
                        }
                    }
                }

                if (picks.YardagePick.HasValue)
                {
                    propResult.Guesses.Add(picker, picks.YardagePick.Value);
                    var miss = Math.Abs(propResult.ActualYardage - picks.YardagePick.Value);
                    if (miss == propResult.ClosestMiss)
                    {
                        propResult.Winners.Add(picker);
                    }
                    else if (miss < propResult.ClosestMiss)
                    {
                        propResult.ClosestMiss = miss;
                        propResult.Winners = [picker];
                    }
                }
                // chart data
                var entries = chartData.Leaderboard[picker];
                var max = entries.Max(m => m.Total);
                var points = correct + (keyPickCorrect ? 1 : 0);
                var entry = entries.FirstOrDefault(e => e.Week == gameDoc.PickWeek)
                    ?? new PickemLeaderboardEntry(
                        gameDoc.PickWeek,
                        points,
                        max + points,
                        missed);

                // scoreboard
            }

            if (!chartData.Weeks.Contains(gameDoc.PickWeek))
            {
                chartData.Weeks.Add(gameDoc.PickWeek);
            }

            if (!scoreboard.Weeks.Contains(gameDoc.PickWeek))
            {
                scoreboard.Weeks.Add(gameDoc.PickWeek);
            }
        }

        return new OkObjectResult($"Week {request.Week} Scored.");
    }

    private static int CalculateActualYards(string statType, ScorePickemWeekRequest request) => statType switch
    {
        "rush+rec" => request.ActualRushYards + request.ActualRecYards,
        "rec" => request.ActualRecYards,
        "pass yds" => request.ActualPassYards,
        "pass+rush" => request.ActualPassYards + request.ActualRushYards,
        _ => 0
    };
}

public record ScorePickemWeekRequest(
    int Year,
    int Week,
    int ActualPassYards,
    int ActualRushYards,
    int ActualRecYards,
    bool PropogateScores);