using EspnDataService;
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
    public partial class BmgcController(
        ICosmosPickemGames cosmosPickemGames,
        IEspnNflService espnNflService,
        PickemBlobService pickemDataService) : Controller
    {
        private readonly ICosmosPickemGames _cosmosPickemGames = cosmosPickemGames;
        private readonly IEspnNflService _espnNflService = espnNflService;
        private readonly PickemBlobService _pickemDataService = pickemDataService;

        [GeneratedRegex(@"^\s*(?<team>\S+)\s+(?<spread>[+-]?\d+(?:\.\d+)?)\s*$", RegexOptions.Compiled)]
        private static partial Regex SpreadPattern();
        private readonly TimeZoneInfo _easternStandardTime = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");

        public IActionResult Index()
        {
            return Redirect("bmgc/playoffs");
        }

        [Route("bmgc/pickem")]
        [OutputCache]
        public async Task<IActionResult> Pickem()
        {
            var model = new PickemData();

            model.ChartDataJson = await _pickemDataService.GetRawAsync("pickem/2026/chart_data.json");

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

        private async Task<Dictionary<string, NflGameResults>> GetCurrentGames(int year, int week)
        {
            var games = await _cosmosPickemGames.GetPickemGames(year, week);
            var espnResult = await _espnNflService.GetNflRegularSeasonGames(year, week);
            var results = new Dictionary<string, NflGameResults>();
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
                            game.Status = GetGameStatus(gameResult.Status);
                            game.Started = false;

                            if (gameResult.Status.Period > 0)
                            {
                                needsUpdate = true;
                                game.Started = true;
                                foreach (var spreadText in game.PickResults.Keys)
                                {
                                    if (TryParseSpread(spreadText, out var team, out var spread))
                                    {
                                        var currentSpread = game.HomeTeam == team
                                            ? game.HomeScore - game.AwayScore
                                            : game.AwayScore - game.HomeScore;
                                        var r = currentSpread + spread;

                                        var newResult = r switch
                                        {
                                            0 => "push",
                                            > 0 => "win",
                                            < 0 => "loss",
                                            _ => "pending"
                                        };
                                        game.PickResults[spreadText] = newResult;
                                    }
                                }
                            }
                        }
                        results.Add(kvp.Key, game);
                    }

                    if (needsUpdate)
                    {
                        gameDoc.Id = $"{gameDoc.Year}.{gameDoc.PickWeek}";
                        await _cosmosPickemGames.UpsertPickemGames(gameDoc);
                    }
                }
            }

            return results;
        }

        private static bool TryParseSpread(string input, out string team, out double spread)
        {
            team = null;
            spread = 0;

            if (string.IsNullOrWhiteSpace(input))
                return false;

            var match = SpreadPattern().Match(input);
            if (!match.Success)
                return false;

            team = match.Groups["team"].Value;
            return double.TryParse(
                match.Groups["spread"].Value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out spread);
        }

        private string GetGameStatus(EspnDataService.NflGameStatus status)
        {
            if (status.Complete)
            {
                return "Final";
            }
            else
            {
                return status.Period switch
                {
                    1 => $"1st {status.Clock}",
                    2 => $"2nd {status.Clock}",
                    3 => $"3rd {status.Clock}",
                    4 => $"4th {status.Clock}",
                    5 => $"OT {status.Clock}",
                    _ => TimeZoneInfo.ConvertTime(status.StartDate, _easternStandardTime).ToString("ddd h:mmtt")
                };
            }
        }
    }
}
