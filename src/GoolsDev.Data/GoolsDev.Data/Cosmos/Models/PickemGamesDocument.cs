namespace GoolsDev.Data.Cosmos.Models;

public class PickemGamesDocument
{
    public string Id => $"{Year}.{PickWeek}";
    public int Week { get; set; }
    public required string PickWeek { get; set; }
    public required int Year { get; set; }
    public List<string> Games { get; set; } = [];
    public YardagePropResults? YardagePropResults { get; set; }
    public Dictionary<string, NflGamePickemResults> NflGameResults { get; set; } = [];
}

public class YardagePropResults
{
    public required string Header { get; set; }
    public required string StatType { get; set; }
    public string? Game { get; set; }
    public List<YardagePropPlayer> Players { get; set; } = [];
    public int ActualYards { get; set; } = 0;
}

public class YardagePropPlayer
{
    public required string Name { get; set; }
    public required string Team { get; set; }
    public int RushingYards { get; set; } = 0;
    public int ReceivingYards { get; set; } = 0;
    public int PassingYards { get; set; } = 0;
}

public class NflGamePickemResults
{
    public string? GameId { get; set; }
    public required string AwayTeam { get; set; }
    public required string HomeTeam { get; set; }
    public double AwayScore { get; set; }
    public double HomeScore { get; set; }
    public string? Status { get; set; }
    public Dictionary<string, string> PickResults { get; set; } = [];
    public bool Complete { get; set; } = false;
    public bool Started { get; set; } = false;
}

