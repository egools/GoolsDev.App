namespace GoolsDev.Data.Models;

public record PickemMetaData
{
    public List<string> Weeks { get; set; } = [];
    public List<string> Pickers { get; set; } = [];
    public int CurrentWeek { get; set; }
}