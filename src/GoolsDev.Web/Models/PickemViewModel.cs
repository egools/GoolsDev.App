using GoolsDev.Data.Cosmos.Models;
using GoolsDev.Data.Models;
using System.Collections.Generic;

namespace GoolsDev.Web.Models
{
    public class PickemViewModel
    {
        public List<string> Weeks { get; set; }
        public List<string> PickerNames { get; set; }
        public string ChartDataJson { get; set; }
        public string CurrentWeek { get; set; }
        public List<WeekPicks> Picks { get; set; }
        public List<YardageProp> YardageProps { get; set; }
        /// <summary>
        /// key = picker name
        /// </summary>
        public Dictionary<string, List<ParlayPick>> ParlayResults { get; set; }
        /// <summary>
        /// key = game name (AWY @ HOM)
        /// </summary>
        public Dictionary<string, NflGamePickemResults> NflGameResults { get; set; }
    }
}
