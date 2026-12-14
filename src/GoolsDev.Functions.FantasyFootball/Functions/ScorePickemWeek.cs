using GoolsDev.Data.BlobStorage;
using GoolsDev.Data.Cosmos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace GoolsDev.Functions.FantasyFootball.Functions;

public class ScorePickemWeek(
    IPickemBlobService pickemBlobService,
    ICosmosPickemGames cosmosPickemGames,
    ILogger<ScorePickemWeek> logger)
{
    private readonly ILogger<ScorePickemWeek> _logger = logger;

    [Function("ScorePickemWeek")]
    public IActionResult Run([HttpTrigger(AuthorizationLevel.Admin, "post")]
        [Microsoft.Azure.Functions.Worker.Http.FromBody] ScorePickemWeekRequest request)
    {



        return new OkObjectResult($"Week {request.Week} Scored.");
    }
}

public record ScorePickemWeekRequest(
    int Year,
    int Week,
    bool PropogateScores);