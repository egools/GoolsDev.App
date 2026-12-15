using GoolsDev.Data.Cosmos.Models;

namespace GoolsDev.Data.Models;

public class PickemData
{
    public List<string> Weeks { get; set; }
    public List<string> PickerNames { get; set; }
    public string ChartDataJson { get; set; }
    public string CurrentWeek { get; set; }
    /// <summary>
    /// key = picker name
    /// </summary>
    public Dictionary<string, List<Pick>> Picks { get; set; }
    /// <summary>
    /// key = pick week
    /// </summary>
    public Dictionary<string, PropResult> PropResults { get; set; }
    /// <summary>
    /// key = picker name
    /// </summary>
    public Dictionary<string, PickemScore> PickemScores { get; set; }
    /// <summary>
    /// key = picker name
    /// </summary>
    public Dictionary<string, List<ParlayPick>> ParlayResults { get; set; }
    /// <summary>
    /// key = game name (AWY @ HOM)
    /// </summary>
    public Dictionary<string, NflGamePickemResults> NflGameResults { get; set; }
}

public record Pick
{
    public string Week { get; set; }
    public string KeyPick { get; set; }
    public int? YardagePick { get; set; }
    public string ParlayPick { get; set; }
    public string BigTenSurvivor { get; set; }
    public string NflSurvivor { get; set; }
    /// <summary>
    /// key = game name (AWY @ HOM)
    /// </summary>
    public Dictionary<string, string> NflPicks { get; set; }
}

public record ParlayPick(
   string Week,
   string Player,
   bool Scored
);

public record PickemScoreboard
{
    public List<string> Weeks { get; set; }
    public List<string> Pickers { get; set; }
    /// <summary>
    /// key = pick week
    /// </summary>
    public Dictionary<string, PropResult> PropResults { get; set; }
    /// <summary>
    /// key = picker name
    /// </summary>
    public Dictionary<string, PickemScore> PickemScores { get; set; }
}

public record PropResult
{
    public string Prop { get; set; }
    public int ActualYardage { get; set; }
    public int ClosestMiss { get; set; }
    public List<string> Winners { get; set; }
    /// <summary>
    /// key = picker name
    /// </summary>
    public Dictionary<string, int> Guesses { get; set; }
}

public record PickemScore
{
    /// <summary>
    /// key = pick week
    /// </summary>
    public Dictionary<string, PickemWeekResult> WeekResults { get; set; }
    public int GamePoints { get; set; }
    public int PropPoints { get; set; }
    public int TotalPoints { get; set; }
}

public record PickemWeekResult(
    int GamePoints,
    int? YardageGuess,
    int PropPoints,
    int WeekTotal,
    bool KeyPickCorrect);

public record CurrentPickemGame(
    string HomeTeam,
    int HomeScore,
    string AwayTeam,
    int AwayScore,
    string GameStatus);