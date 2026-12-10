using System.Collections.Generic;

namespace GoolsDev.Web.Models
{
    public class PickemChartData
    {
        public List<string> Weeks { get; set; } = [];
        public List<string> Pickers { get; set; } = [];
        public Dictionary<string, List<PickemLeaderboardEntry>> Leaderboard { get; set; } = [];
        public Yardage Yardage { get; set; } = new();
    }

    public record PickemLeaderboardEntry(
        string Week, 
        int Points, 
        int Total, 
        bool Missed);

    public class Yardage
    {
        public List<YardageProp> Props { get; set; } = [];
        public Dictionary<string, List<YardageGuess>> Guesses { get; set; } = [];
    }

    public record YardageProp(
        string Week, 
        string Players, 
        string StatType, 
        int Actual, 
        string Detail)
    {
        public List<string> Winners { get; set; } = [];
    }

    public record YardageGuess(
        int? Yards, 
        bool IsInfinite, 
        string Week);
}
