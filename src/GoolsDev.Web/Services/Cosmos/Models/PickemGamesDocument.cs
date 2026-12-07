using System.Collections.Generic;

namespace GoolsDev.Web.Services.Cosmos
{
    public class PickemGamesDocument
    {

        public string Id { get; set; }
        public int Week { get; set; }
        public string PickWeek { get; set; }
        public int Year { get; set; }
        public YardagePropResults YardagePropResults { get; set; }
        public Dictionary<string, NflGameResults> NflGameResults { get; set; }
    }

    public class YardagePropResults
    {
        public string Header { get; set; }
        public string StatType { get; set; }
        public string Game { get; set; }
        public Player[] Players { get; set; }
        public int ActualYards { get; set; }
    }

    public class Player
    {
        public string Name { get; set; }
        public string Team { get; set; }
        public int RushingYards { get; set; }
        public int ReceivingYards { get; set; }
        public int PassingYards { get; set; }
    }

    public class NflGameResults
    {
        public string GameId { get; set; }
        public string AwayTeam { get; set; }
        public string HomeTeam { get; set; }
        public double AwayScore { get; set; }
        public double HomeScore { get; set; }
        public string Status { get; set; }
        public Dictionary<string, string> PickResults { get; set; }
        public bool Complete { get; set; }
        public bool Started { get; set; }
    }
}

