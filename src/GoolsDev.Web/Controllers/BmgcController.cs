using GoolsDev.Data.BlobStorage;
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
    IPickemBlobService pickemDataService,
    IPickemDataManager pickemDataManager,
    IConfiguration config) : Controller
{
    private readonly int _defaultPickemYear = config.GetValue<int?>("DefaultPickemYear") ?? 2026;
    private readonly int _currentPickemWeek = config.GetValue<int?>("CurrentPickemWeek") ?? 14;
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

        var parlayResults = await pickemDataService.GetParlays(_defaultPickemYear);
        model.ParlayResults = parlayResults;

        var picks = await pickemDataService.GetPicksNew(_defaultPickemYear);
        model.Picks = picks;

        var metadata = await pickemDataService.GetMetaData(_defaultPickemYear);
        var pickemScoreboard = await pickemDataService.GetProps(_defaultPickemYear);
        var gameDocs = await pickemDataManager.GetCurrentGames(_defaultPickemYear, _currentPickemWeek, true);
        model.Weeks = metadata.Weeks;
        model.PickerNames = metadata.Pickers;
        model.YardageProps = await pickemDataService.GetProps(_defaultPickemYear);
        model.NflGameResults = gameDocs.SelectMany(doc => doc.NflGameResults).ToDictionary();
        model.CurrentWeek = _currentPickemWeek.ToString();

        var pickemScores = new Dictionary<string, List<object>>();

        foreach(var picker in metadata.Pickers)
        {
            var pickerPicks = picks
                .Where(p => p.Picker == picker)
                .OrderBy(p => p.Week);
            var scores = new List<object>();
            var scoreTotal = 0;
            foreach(var pick in pickerPicks)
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
