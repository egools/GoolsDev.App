using GoolsDev.Data.Cosmos.Models;

namespace GoolsDev.Data.Models;

public class PickemData
{
    public List<string> Weeks { get; set; }
    public List<string> PickerNames { get; set; }
    public string ChartDataJson { get; set; }
    public string CurrentWeek { get; set; }
    public List<PickNew> Picks { get; set; }
    public List<YardagePropNew> YardageProps { get; set; }
    /// <summary>
    /// key = picker name
    /// </summary>
    public Dictionary<string, List<ParlayPick>> ParlayResults { get; set; }
    /// <summary>
    /// key = game name (AWY @ HOM)
    /// </summary>
    public Dictionary<string, NflGamePickemResults> NflGameResults { get; set; }
}

public record ParlayPick(
   string Week,
   string Player,
   bool Scored
);


/*------------------------------------------*/


public class PickNew
{
    public required string Picker { get; set; }
    public required int Week { get; set; }
    public required string PickWeek { get; set; }
    public string? KeyPick { get; set; }
    public int? YardagePick { get; set; }
    public string? ParlayPick { get; set; }
    public string? BigTenSurvivor { get; set; }
    public string? NflSurvivor { get; set; }

    /// <summary>
    /// key = game name (AWY @ HOM), value = spread pick (HOM +2.5)
    /// </summary>
    public Dictionary<string, string> NflPicks { get; set; } = [];
    public int GamePoints { get; set; }
    public int PropPoints { get; set; }
    public int WeekTotal { get; set; }
    public bool KeyPickCorrect { get; set; }
    public bool Missed { get; set; }
}

public class YardagePropNew
{
    public required int Week { get; set; }
    public required string PickWeek { get; set; }
    public required string Header { get; set; }
    public required string HeaderPlayers { get; set; }
    public required string HeaderStatType { get; set; }

    public List<YardagePropPlayerNew> Players { get; set; } = [];
    public int? ActualYards { get; set; }
    public int ClosestMiss { get; set; } = int.MaxValue;
    public List<string> Winners { get; set; } = [];

    /// <summary>
    /// key = picker name, value = yards
    /// </summary>
    public Dictionary<string, int> Guesses { get; set; } = [];
}

public class YardagePropPlayerNew
{
    public required string Name { get; set; }
    public required string StatType { get; set; }
    public string? Game { get; set; }
    public required string? Team { get; set; }
    public int? RushingYards { get; set; }
    public int? ReceivingYards { get; set; }
    public int? PassingYards { get; set; }
}

public record PickemMetaData(
    List<string> Weeks,
    List<string> Pickers);