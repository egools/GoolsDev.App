using EspnDataService;
using GoolsDev.App.Models;
using GoolsDev.App.Services;
using GoolsDev.App.Services.Cosmos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace GoolsDev.App.Controllers
{
    public class BmgcController(
        IWebHostEnvironment env,
        ICosmosPickemGames cosmosPickemGames,
        IEspnNflService espnNflService,
        PickemDataService pickemDataService) : Controller
    {
        private readonly ICosmosPickemGames _cosmosPickemGames = cosmosPickemGames;
        private readonly IEspnNflService _espnNflService = espnNflService;
        private readonly IWebHostEnvironment _env = env;
        private readonly PickemDataService _pickemDataService = pickemDataService;
        private readonly string _rootDataPath = Path.Combine(env.ContentRootPath, "Data", "Pickem");
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public IActionResult Index()
        {
            return Redirect("bmgc/playoffs");
        }

        [Route("bmgc/loadgames")]
        public async Task<IActionResult> LoadGames()
        {
            var weeks = GetDataFile<List<PickemGamesDocument>>("pickem_games_2026.json");

            foreach (var weekPicks in weeks)
            {
                weekPicks.Id = $"{weekPicks.Year}.{weekPicks.PickWeek}";
                await _cosmosPickemGames.UpsertPickemGames(weekPicks);
            }

            return Redirect("pickem");
        }

        [Route("bmgc/pickem")]
        [OutputCache(PolicyName = "Expire60m")]
        public async Task<IActionResult> Pickem()
        {
            var model = new PickemData();

            model.ChartDataJson = await _pickemDataService.GetRawAsync("pickem/2026/chart_data.json");

            var parlayResults = GetDataFile<Dictionary<string, List<ParlayPick>>>("pickem_parlays_2026.json");
            model.ParlayResults = parlayResults;

            var picks = GetDataFile<Dictionary<string, List<Pick>>>("pickem_picks_2026.json");
            model.Picks = picks;

            var pickemScoreboard = GetDataFile<PickemScoreboard>("pickem_scores_2026.json");
            model.Weeks = pickemScoreboard.Weeks;
            model.PickerNames = pickemScoreboard.Pickers;
            model.PropResults = pickemScoreboard.PropResults;
            model.PickemScores = pickemScoreboard.PickemScores;

            return View("Pickem", model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private T GetDataFile<T>(string fileName)
        {
            var filePath = Path.Combine(_rootDataPath, fileName);
            var fileText = System.IO.File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<T>(fileText, _jsonOptions);
        }
    }
}
