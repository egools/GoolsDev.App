using GoolsDev.Data.Cosmos.Models;
using System.Globalization;
using System.Text.RegularExpressions;

namespace GoolsDev.Data;

public static partial class NflGameHelper
{
    [GeneratedRegex(@"^\s*(?<team>\S+)\s+(?<spread>[+-]?\d+(?:\.\d+)?)\s*$", RegexOptions.Compiled)]
    private static partial Regex SpreadPattern();

    [GeneratedRegex(@"^\s*(?:(?<away>[A-Za-z]{2,4})\s*@\s*(?<home>[A-Za-z]{2,4})|(?<home>[A-Za-z]{2,4})\s+vs?\.?\s+(?<away>[A-Za-z]{2,4}))\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled, "en-US")]
    private static partial Regex MatchupPattern();

    private static readonly TimeZoneInfo _easternStandardTime = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");

    public static string EvaluateSpread(NflGamePickemResults game, string spreadText)
    {
        if (!TryParseSpread(spreadText, out var team, out var spreadValue))
        {
            return "invalid";
        }

        var actualMargin = game.HomeTeam == team
            ? game.HomeScore - game.AwayScore
            : game.AwayScore - game.HomeScore;
        var result = actualMargin + spreadValue;
        return result switch
        {
            0 => "push",
            > 0 => "win",
            < 0 => "loss",
            _ => "pending"
        };
    }

    public static bool TryParseSpread(string spreadText, out string? team, out double spreadValue)
    {
        team = null;
        spreadValue = 0;

        if (string.IsNullOrWhiteSpace(spreadText))
            return false;

        var match = SpreadPattern().Match(spreadText);
        if (!match.Success)
            return false;

        team = match.Groups["team"].Value;
        return double.TryParse(
            match.Groups["spread"].Value,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out spreadValue);
    }

    public static string BuildGameStatus(
        bool complete,
        int period,
        string clock,
        DateTime startDate)
    {
        return (period, complete) switch
        {
            (_, true) => "Final",
            (1, _) => $"1st {clock}",
            (2, _) => $"2nd {clock}",
            (3, _) => $"3rd {clock}",
            (4, _) => $"4th {clock}",
            (5, _) => $"OT {clock}",
            _ => TimeZoneInfo.ConvertTime(startDate, _easternStandardTime).ToString("ddd h:mmtt")
        };
    }


    public static bool TryParseMatchup(string matchupText, out (string Home, string Away) matchup)
    {
        var match = MatchupPattern().Match(matchupText ?? "");
        if (!match.Success)
        {
            matchup = (string.Empty, string.Empty);
            return false;
        }

        matchup =
            (match.Groups["home"].Value.ToUpperInvariant(),
            match.Groups["away"].Value.ToUpperInvariant());
        return true;
    }
}
