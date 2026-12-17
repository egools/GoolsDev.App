using GoolsDev.Data.Models;

namespace GoolsDev.Data.Helpers;

public static class NflPlayerHelper
{
    public static int CalculateActualYards(YardagePropPlayer player)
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
