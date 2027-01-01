using GoolsDev.Data.BlobStorage;
using GoolsDev.Data.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GoolsDev.Functions.FantasyFootball.Functions.Pickem;

public class AddUpdatePickemPicks(
    IPickemStorageService pickemBlobService,
    ILogger<AddUpdatePickemPicks> logger)
{
    [Function("AddUpdatePickemPicks")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Admin, "post")]
       HttpRequest req,
       [Microsoft.Azure.Functions.Worker.Http.FromBody] AddUpdatePickemPicksRequest request
    )
    {
        var allPicks = await pickemBlobService.GetPicksAsync(request.Year);
        var allProps = await pickemBlobService.GetPropsAsync(request.Year);
        var allParlays = await pickemBlobService.GetParlaysAsync(request.Year);

        foreach (var pickSet in request.PickSets)
        {
            var (valid, message) = ValidatePickSet(pickSet);
            if (!valid)
            {
                return new BadRequestObjectResult(message);
            }

            var existingPicks = allPicks.FirstOrDefault(p => p.Picker == pickSet.Picker &&
                p.Week == pickSet.Week &&
                p.PickWeek == pickSet.PickWeek);

            if (existingPicks is null)
            {
                allPicks.Add(pickSet);
            }
            else
            {
                existingPicks.KeyPicks = pickSet.KeyPicks ?? existingPicks.KeyPicks;
                existingPicks.YardagePick = pickSet.YardagePick ?? existingPicks.YardagePick;
                existingPicks.ParlayPick = pickSet.ParlayPick ?? existingPicks.ParlayPick;
                existingPicks.BigTenSurvivor = pickSet.BigTenSurvivor ?? existingPicks.BigTenSurvivor;
                existingPicks.NflSurvivor = pickSet.NflSurvivor ?? existingPicks.NflSurvivor;
                existingPicks.Missed = false;
                foreach (var kvp in pickSet.NflPicks)
                {
                    existingPicks.NflPicks[kvp.Key] = kvp.Value;
                }
            }

            var prop = allProps.FirstOrDefault(p => p.Week == pickSet.Week && p.PickWeek == pickSet.PickWeek);
            if (prop is null)
            {
                return new BadRequestObjectResult("Props have not been added for this week yet.");
            }

            if (pickSet.YardagePick.HasValue)
            {
                prop.Guesses[pickSet.Picker] = pickSet.YardagePick.Value;
            }

            if (!allParlays.TryGetValue(pickSet.Picker, out var pickerParlays))
            {
                return new BadRequestObjectResult("Picker not found in parlays.");
            }

            var existingParlay = pickerParlays.FirstOrDefault(p => p.Week == pickSet.PickWeek);
            var newPick = new ParlayPick(pickSet.PickWeek, pickSet.ParlayPick, null);
            if (existingParlay is null)
            {
                pickerParlays.Add(newPick);
            }
            else
            {
                existingParlay = newPick;
            }

        }

        await pickemBlobService.UploadPicksAsync(request.Year, allPicks);
        await pickemBlobService.UploadPropsAsync(request.Year, allProps);
        await pickemBlobService.UploadParlaysAsync(request.Year, allParlays);

        return new OkObjectResult("Picks Added.");
    }

    private static (bool valid, string message) ValidatePickSet(WeekPicks picks)
    {
        if (string.IsNullOrEmpty(picks.Picker))
            return (false, "A pick set is missing a picker name.");

        if (string.IsNullOrEmpty(picks.PickWeek))
            return (false, "A pick set is missing a pick week.");
        if (picks.Week <= 0)
            return (false, "A pick set is missing a valid week.");

        return (true, string.Empty);
    }
}

public record AddUpdatePickemPicksRequest(
    int Year,
    List<WeekPicks> PickSets);