namespace GoolsDev.Data.Models;

public class YardageProp
{
    public required int Week { get; set; }
    public required string PickWeek { get; set; }
    public required string Header { get; set; }
    public required string HeaderPlayers { get; set; }
    public required string HeaderStatType { get; set; }

    public List<YardagePropPlayer> Players { get; set; } = [];
    public int? ActualYards { get; set; }
    public int ClosestMiss { get; set; } = int.MaxValue;
    public List<string> Winners { get; set; } = [];

    /// <summary>
    /// key = picker name, value = yards
    /// </summary>
    public Dictionary<string, int> Guesses { get; set; } = [];
}
