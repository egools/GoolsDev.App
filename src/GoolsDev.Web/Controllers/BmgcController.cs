using EspnDataService;
using GoolsDev.Data;
using GoolsDev.Data.BlobStorage;
using GoolsDev.Data.Cosmos;
using GoolsDev.Data.Cosmos.Models;
using GoolsDev.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GoolsDev.Web.Controllers
{
    public class BmgcController(
        ICosmosPickemGames cosmosPickemGames,
        IEspnNflService espnNflService,
        PickemBlobService pickemDataService) : Controller
    {
        private readonly ICosmosPickemGames _cosmosPickemGames = cosmosPickemGames;
        private readonly IEspnNflService _espnNflService = espnNflService;
        private readonly PickemBlobService _pickemDataService = pickemDataService;

        public IActionResult Index()
        {
            return Redirect("bmgc/playoffs");
        }

        [Route("bmgc/pickem")]
        [OutputCache]
        public async Task<IActionResult> Pickem()
        {
            var model = new PickemData
            {
                ChartDataJson = await _pickemDataService.GetRawAsync("pickem/2026/chart_data.json")
            };

            var parlayResults = await _pickemDataService.GetAsync<Dictionary<string, List<ParlayPick>>>("pickem/2026/parlays.json");
            model.ParlayResults = parlayResults;

            var picks = await _pickemDataService.GetAsync<Dictionary<string, List<Pick>>>("pickem/2026/picks.json");
            model.Picks = picks;

            var pickemScoreboard = await _pickemDataService.GetAsync<PickemScoreboard>("pickem/2026/scores.json");
            model.Weeks = pickemScoreboard.Weeks;
            model.PickerNames = pickemScoreboard.Pickers;
            model.PropResults = pickemScoreboard.PropResults;
            model.PickemScores = pickemScoreboard.PickemScores;
            model.NflGameResults = await GetCurrentGames(2026, 13);
            model.CurrentWeek = "13";

            return View("Pickem", model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private async Task<Dictionary<string, NflGamePickemResults>> GetCurrentGames(int year, int week)
        {
            var games = await _cosmosPickemGames.GetPickemGames(year, week);
            var espnResult = await _espnNflService.GetNflRegularSeasonGames(year, week);
            var results = new Dictionary<string, NflGamePickemResults>();
            var needsUpdate = false;

            if (espnResult.Success)
            {
                var gameResults = espnResult.Data;
                var weekGames = games.Where(g => g.Week == week && g.Year == year);
                foreach (var gameDoc in weekGames)
                {
                    foreach (var kvp in gameDoc.NflGameResults)
                    {
                        var game = kvp.Value;
                        NflGame gameResult;
                        if (!string.IsNullOrEmpty(game.GameId))
                        {
                            gameResult = gameResults.FirstOrDefault(g => g.GameId == game.GameId);
                        }
                        else
                        {
                            gameResult = gameResults.FirstOrDefault(g =>
                                g.HomeTeam.ShortName == game.HomeTeam &&
                                g.AwayTeam.ShortName == game.AwayTeam);
                        }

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
                        results.Add(kvp.Key, game);
                    }

                    if (needsUpdate)
                    {
                        await _cosmosPickemGames.UpsertPickemGames(gameDoc);
                    }
                }
            }

            return results;
        }

        //private void UpdateScores()
    }
}
