using GoolsDev.Data.BlobStorage;
using GoolsDev.Data.Helpers;
using GoolsDev.Data.Managers;
using GoolsDev.Data.Models;
using GoolsDev.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace GoolsDev.Web.Controllers;

public class BmgcController(
    IPickemStorageService pickemDataService,
    IPickemDataManager pickemDataManager,
    IConfiguration config) : Controller
{
    private readonly int _defaultPickemYear = config.GetValue<int?>("DefaultPickemYear") ?? 2026;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public IActionResult Index()
    {
        return Redirect("bmgc/pickem");
    }

    [Route("bmgc/pickem")]
    [OutputCache]
    public async Task<IActionResult> Pickem()
    {
        var model = new PickemViewModel();

        var parlayResults = await pickemDataService.GetParlaysAsync(_defaultPickemYear);
        model.ParlayResults = parlayResults;

        var picks = await pickemDataService.GetPicksAsync(_defaultPickemYear);
        model.Picks = picks;

        var metadata = await pickemDataService.GetMetaDataAsync(_defaultPickemYear);
        model.Weeks = metadata.Weeks;
        model.PickerNames = metadata.Pickers;
        model.YardageProps = await pickemDataService.GetPropsAsync(_defaultPickemYear);
        foreach (var prop in model.YardageProps.Where(p => p.Week == metadata.CurrentWeek))
        {
            foreach (var player in prop.Players)
            {
                (player.PassingYards, player.RushingYards, player.ReceivingYards, player.GameStarted) =
                    await pickemDataManager.GetPlayerYards(player.GameId, player.PlayerId);
            }
            prop.ActualYards = prop.Players.Sum(NflPlayerHelper.CalculateActualYards);
        }

        var gameDocs = await pickemDataManager.GetUpdatedGames(_defaultPickemYear, metadata.CurrentWeek);
        model.NflGameResults = gameDocs.SelectMany(doc => doc.NflGameResults).ToDictionary();
        model.CurrentWeek = metadata.CurrentWeek.ToString();

        var pickemScores = new Dictionary<string, List<object>>();

        foreach (var picker in metadata.Pickers)
        {
            var pickerPicks = picks
                .Where(p => p.Picker == picker)
                .OrderBy(p => p.Week);
            var scores = new List<object>();
            var scoreTotal = 0;
            foreach (var pick in pickerPicks)
            {
                scoreTotal += pick.WeekTotal;
                scores.Add(new
                {
                    pickWeek = pick.PickWeek,
                    points = pick.WeekTotal,
                    total = scoreTotal,
                    missed = pick.Missed,
                });
            }
            pickemScores.Add(picker, scores);
        }

        model.ChartDataJson = JsonSerializer.Serialize(
        new
        {
            weeks = model.Weeks,
            pickers = model.PickerNames,
            scores = pickemScores,
            yardageProps = model.YardageProps
        }, _jsonOptions);

        return View("Pickem", model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
