namespace GoolsDev.Data.Models;

public class YardagePropPlayer
{
    public string? PlayerId { get; set; }
    public required string Name { get; set; }
    public required string StatType { get; set; }
    public string? Game { get; set; }
    public string? GameId { get; set; }
    public required string? Team { get; set; }
    public int? RushingYards { get; set; }
    public int? ReceivingYards { get; set; }
    public int? PassingYards { get; set; }
    public bool GameStarted { get; set; }
}
