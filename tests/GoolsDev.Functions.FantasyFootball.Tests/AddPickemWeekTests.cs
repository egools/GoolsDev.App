using EspnDataService;
using GoolsDev.Data.BlobStorage;
using GoolsDev.Data.Cosmos;
using GoolsDev.Functions.FantasyFootball.Functions.Pickem;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace GoolsDev.Functions.FantasyFootball.Tests;

public class Tests
{

    private AddUpdatePickemWeek _sut;
    private readonly IEspnNflService espnNflService = Substitute.For<IEspnNflService>();
    private readonly IPickemStorageService pickemBlobService = Substitute.For<IPickemStorageService>();
    private readonly ICosmosPickemGames cosmosNflGames = Substitute.For<ICosmosPickemGames>();

    [OneTimeSetUp]
    public void Setup()
    {
        _sut = new AddUpdatePickemWeek(
            cosmosNflGames,
            pickemBlobService,
            espnNflService,
            null);
    }

    [Test]
    public async Task AddPickemWeek()
    {
        var year = 2026;
        var week = 14;

        espnNflService
            .GetNflRegularSeasonGames(year, week)
            .Returns(ActiveGames());

        var actual = await _sut.Run(new AddPickemWeekRequest(
                Week: 14,
                PickWeek: "14",
                Year: 2026,
                Games: new()
                {
                    { "DAL @ DET", ["DET +1.5", "DAL -1.5" ] }
                },
                YardageHeader: "",
                HeaderPlayers: "",
                HeaderStatType: "",
                YardagePlayers: []));

        await cosmosNflGames.Received().UpsertPickemGames(Arg.Any<Data.Cosmos.Models.PickemGamesDocument>());
        Assert.IsInstanceOf<OkResult>(actual);
    }

    private static EspnResult<IEnumerable<NflGame>> ActiveGames() => new([CowboysAtLions(ActiveStatus)])
    {
        Success = true
    };

    private static NflGame CowboysAtLions(NflGameStatus status) => new()
    {
        GameId = "111",
        HomeTeam = Detroit!,
        AwayTeam = Dallas!,
        GameName = "",
        SeasonType = NflSeasonType.RegularSeason,
        Week = 1,
        Year = 2026,
        Status = status

    };

    private static readonly NflGameTeam Detroit = new()
    {
        TeamId = "1",
        Location = "Detroit",
        Nickname = "Lions",
        ShortName = "DET",
        Color = "blue",
        AlternateColor = "white",
        IsActive = true,
        Record = new NflRecord
        {
            Overall = "10-1",
            Home = "5-1",
            Away = "5-0",
        },
        Score = 21,
        Winner = false,
        GameStatus = "status"
    };

    private static readonly NflGameTeam Dallas = new()
    {
        TeamId = "2",
        Location = "Dallas",
        ShortName = "DAL",
        Nickname = "Cowboys",
        Color = "white",
        AlternateColor = "blue",
        IsActive = true,
        Record = new NflRecord
        {
            Overall = "10-1",
            Home = "5-1",
            Away = "5-0",
        },
        Score = 20,
        Winner = false,
        GameStatus = "status"
    };

    private static readonly NflGameStatus CompleteStatus = new()
    {
        Period = 4,
        Complete = true,
        Clock = "0:00",
        StartDate = DateTime.Now.AddDays(-1)
    };
    private static readonly NflGameStatus ActiveStatus = new()
    {
        Period = 2,
        Complete = false,
        Clock = "3:40",
        StartDate = DateTime.Now.AddHours(-1)
    };

    private static readonly NflGameStatus NotStartedStatus = new()
    {
        Period = 0,
        Complete = false,
        Clock = "0:00",
        StartDate = DateTime.Now.AddDays(1)
    };
}