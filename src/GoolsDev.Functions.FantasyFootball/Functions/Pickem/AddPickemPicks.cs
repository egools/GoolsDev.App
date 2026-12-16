using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace GoolsDev.Functions.FantasyFootball.Functions.Pickem;

public class AddPickemPicks
{
    private readonly ILogger<AddPickemPicks> _logger;

    public AddPickemPicks(ILogger<AddPickemPicks> logger)
    {
        _logger = logger;
    }

    [Function("AddPickemPicks")]
    public IActionResult Run([HttpTrigger(AuthorizationLevel.Admin, "get", "post")] HttpRequest req)
    {
        _logger.LogInformation("C# HTTP trigger function processed a request.");
        return new OkObjectResult("Welcome to Azure Functions!");
    }
}