namespace GoolsDev.Data.Models;

public class WeekPicks
{
    public required string Picker { get; set; }
    public required int Week { get; set; }
    public required string PickWeek { get; set; }
    public string[]? KeyPicks { get; set; }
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
