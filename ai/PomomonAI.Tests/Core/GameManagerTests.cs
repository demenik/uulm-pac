using PomomonAI.Configuration;
using PomomonAI.Core;
using PomomonAI.MCTS;
using PomomonAI.Network;
using PomomonAI.State;
using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Tests.Core.Game;

[Collection("GameTests")]
public class GameManagerTests
{
    private GameManager CreateGameManager(ClientState state)
    {
        var config = new AIConfig { ServerUrl = "ws://localhost", Name = "Test" };
        var network = new ServerConnectionService(config);
        return new GameManager(state, network, config, new GameStatisticsTracker(new AIConfig()));
    }

    [Fact]
    public async Task HandleMessageAsync_SupplyUpdate_UpdatesOwnedBerriesCorrectly()
    {
        var myPlayerId = Guid.NewGuid();
        var state = new ClientState { PlayerId = myPlayerId };
        var manager = CreateGameManager(state);

        var supplyUpdate = new SupplyUpdateData
        {
            Poms = new List<Pom>(),
            BerriesAmount = new List<BerryInfo>
            {
                new BerryInfo { PlayerId = Guid.NewGuid(), Spent = 2, Gained = 5, Total = 12 },
                new BerryInfo { PlayerId = myPlayerId, Spent = 1, Gained = 4, Total = 15 }
            }
        };

        await manager.HandleMessageAsync(MessageType.SUPPLY_UPDATE, supplyUpdate);

        Assert.Equal(15, manager.SimState.Player.OwnedBerries);
    }

    [Fact]
    public async Task HandleMessageAsync_SupplyUpdate_SynchronizesAllPoms()
    {
        var myPlayerId = Guid.NewGuid();
        var state = new ClientState { PlayerId = myPlayerId };
        var manager = CreateGameManager(state);

        var pomId1 = Guid.NewGuid();
        var pomId2 = Guid.NewGuid();

        var supplyUpdate = new SupplyUpdateData
        {
            Poms = new List<Pom>
            {
                new Pom { PomId = pomId1, OwnerId = myPlayerId, Type = PomType.WATER, X = 1, Y = 2, Fed = true },
                new Pom { PomId = pomId2, OwnerId = Guid.NewGuid(), Type = PomType.FIRE, X = 3, Y = 4, Fed = false }
            },
            BerriesAmount = new List<BerryInfo>
            {
                new BerryInfo { PlayerId = myPlayerId, Spent = 0, Gained = 0, Total = 10 }
            }
        };

        await manager.HandleMessageAsync(MessageType.SUPPLY_UPDATE, supplyUpdate);

        var myPoms = manager.SimState.Poms.AsSpan(0, manager.SimState.PomCount);
        Assert.Equal(2, myPoms.Length);
        Assert.Equal(manager.Mapper.GetOrAdd(pomId1), myPoms[0].PomId);
        Assert.Equal(PomType.WATER, myPoms[0].Type);
        Assert.True(myPoms[0].Fed);
        Assert.Equal(1, myPoms[0].X);
    }

    [Fact]
    public async Task HandleMessageAsync_SupplyUpdate_UpdatesEnemyBerries()
    {
        var myPlayerId = Guid.NewGuid();
        var enemyPlayerId = Guid.NewGuid();
        var state = new ClientState { PlayerId = myPlayerId };
        var manager = CreateGameManager(state);

        var supplyUpdate = new SupplyUpdateData
        {
            Poms = new List<Pom>(),
            BerriesAmount = new List<BerryInfo>
            {
                new BerryInfo { PlayerId = myPlayerId, Spent = 0, Gained = 0, Total = 10 },
                new BerryInfo { PlayerId = enemyPlayerId, Spent = 3, Gained = 7, Total = 14 }
            }
        };

        await manager.HandleMessageAsync(MessageType.SUPPLY_UPDATE, supplyUpdate);

        Assert.Equal(1, manager.SimState.EnemyCount);
        Assert.Equal(14, manager.SimState.Enemies[0].OwnedBerries);
        Assert.Equal(3, manager.SimState.Enemies[0].SpentBerries);
        Assert.Equal(7, manager.SimState.Enemies[0].GainedBerries);
    }

    [Fact]
    public async Task HandleMessageAsync_SupplyUpdate_ClearsOldPoms()
    {
        var myPlayerId = Guid.NewGuid();
        var state = new ClientState { PlayerId = myPlayerId };
        var manager = CreateGameManager(state);

        var newOwnPomId = Guid.NewGuid();
        var supplyUpdate = new SupplyUpdateData
        {
            Poms = new List<Pom>
            {
                new Pom { PomId = newOwnPomId, OwnerId = myPlayerId, Type = PomType.PLANT, X = 3, Y = 3, Fed = true }
            },
            BerriesAmount = new List<BerryInfo>
            {
                new BerryInfo { PlayerId = myPlayerId, Spent = 0, Gained = 0, Total = 10 }
            }
        };

        await manager.HandleMessageAsync(MessageType.SUPPLY_UPDATE, supplyUpdate);

        Assert.Equal(1, manager.SimState.PomCount);
        Assert.Equal(manager.Mapper.GetOrAdd(newOwnPomId), manager.SimState.Poms[0].PomId);
        Assert.Equal(PomType.PLANT, manager.SimState.Poms[0].Type);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HandleMessageAsync_PausedMessage_UpdatesIsPausedState(bool isPaused)
    {
        var state = new ClientState();
        var manager = CreateGameManager(state);

        var pausedData = new PausedData { Paused = isPaused, TimerStart = 12345 };

        await manager.HandleMessageAsync(MessageType.PAUSED, pausedData);

        Assert.Equal(isPaused, manager.IsPaused);
    }

    [Fact]
    public async Task Reset_ResetsStateToDefaults()
    {
        var state = new ClientState();
        var manager = CreateGameManager(state);

        await manager.HandleMessageAsync(MessageType.PAUSED, new PausedData { Paused = true });
        Assert.True(manager.IsPaused);

        manager.Reset();

        Assert.False(manager.IsPaused);
        Assert.Equal(0, manager.SimState.PomCount);
    }

    [Fact]
    public async Task HandleMessageAsync_PhaseStart_PlacementPhase_Disconnected_DoesNotThrow()
    {
        var state = new ClientState();
        var manager = CreateGameManager(state);

        var phaseStart = new PhaseStartData
        {
            Phase = PhaseType.PLACEMENT_PHASE,
            ActionEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 1000,
            PhaseEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 2000,
            Round = 1
        };

        var exception = await Record.ExceptionAsync(() =>
            manager.HandleMessageAsync(MessageType.PHASE_START, phaseStart));

        Assert.Null(exception);
    }

    [Fact]
    public void SaveStatistics_CreatesCsvFileWithHeadersAndData()
    {
        var state = new ClientState();
        var manager = CreateGameManager(state);

        // Add a dummy stat via reflection since _gameStats is private
        var statsField = typeof(GameManager).GetField(
            "_gameStats",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var statsList = (System.Collections.IList)statsField!.GetValue(manager)!;
        statsList.Add(new MctsSearchStats { Round = 1, Phase = PhaseType.SUPPLY_PHASE });

        // SaveStatistics writes to a stats folder inside the current directory
        var statsDir = Path.Combine(Directory.GetCurrentDirectory(), "stats");
        if (Directory.Exists(statsDir))
            Directory.Delete(statsDir, true);

        Environment.SetEnvironmentVariable("POMOMON_FORCE_STATS_ENABLED", "true");
        manager.SaveStatistics();
        Environment.SetEnvironmentVariable("POMOMON_FORCE_STATS_ENABLED", null);

        Assert.True(Directory.Exists(statsDir));
        var files = Directory.GetFiles(statsDir, "mcts_stats_*.csv");
        Assert.Single(files);

        var content = File.ReadAllText(files[0]);
        Assert.Contains("Round,Phase,TimeTakenMs,Threads,Iterations,MaxDepth,NodesCreated,BestValue", content);

        // Clean up
        Directory.Delete(statsDir, true);
    }

    [Theory]
    // 5000ms => expected limit is baseTimeLimitMs = 10 * 95 = 950ms
    [InlineData(5000, 950)]
    // 800ms => expected limit is 800 - 500 = 300ms
    [InlineData(800, 300)]
    // 300ms => expected limit is 0 (Math.Max(0, 300-500))
    [InlineData(300, 0)]
    public async Task HandleMessageAsync_PhaseStart_SetsDynamicTimeLimit(long remainingMs, int expectedLimitMs)
    {
        var config = new AIConfig { ServerUrl = "ws://localhost", Name = "Test", ComplexityFactor = 10 };
        var state = new ClientState
        {
            PlayerId = Guid.NewGuid(),
            MatchConfig = MatchConfig.Default,
            BoardConfig = BoardConfig.Default
        };
        var network = new ServerConnectionService(config);
        var manager = new GameManager(state, network, config, new GameStatisticsTracker(new AIConfig()));

        var phaseStart = new PhaseStartData
        {
            Phase = PhaseType.MOVEMENT_PHASE,
            ActionEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + remainingMs,
            PhaseEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + remainingMs + 1000,
            Round = 1
        };

        await manager.HandleMessageAsync(MessageType.PHASE_START, phaseStart);

        long expectedTicks = expectedLimitMs * System.Diagnostics.Stopwatch.Frequency / 1000;

        var searchManagerField = typeof(GameManager).GetField(
            "_searchManager",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        var searchManager = searchManagerField!.GetValue(manager);

        var timeLimitField = searchManager!
            .GetType()
            .GetField(
                "_timeLimitTicks",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
        long actualTicks = (long)timeLimitField!.GetValue(searchManager)!;

        long diffMs = Math.Abs(expectedTicks - actualTicks) / (System.Diagnostics.Stopwatch.Frequency / 1000);
        Assert.True(diffMs <= 50, $"Expected {expectedLimitMs}ms, got {actualTicks / (System.Diagnostics.Stopwatch.Frequency / 1000)}ms");
    }

    [Theory]
    [InlineData(PhaseType.PLACEMENT_PHASE)]
    [InlineData(PhaseType.MOVEMENT_PHASE)]
    [InlineData(PhaseType.FIGHT_PHASE)]
    public async Task HandleMessageAsync_PhaseStart_RandomMode_ExecutesRandomMovesWithoutError(PhaseType phase)
    {
        var config = new AIConfig { ServerUrl = "ws://localhost", Name = "Test", RandomMode = true };
        var state = new ClientState
        {
            PlayerId = Guid.NewGuid(),
            MatchConfig = MatchConfig.Default,
            BoardConfig = BoardConfig.Default
        };
        var network = new ServerConnectionService(config);
        var manager = new GameManager(state, network, config, new GameStatisticsTracker(config));
        manager.Initialize();

        // Add dummy pom so it has something to move/fight
        manager.SimState.PomCount = 1;
        manager.SimState.Poms[0] = new SimPom { OwnerId = manager.Mapper.GetOrAdd(state.PlayerId.Value), X = 0, Y = 0 };

        var phaseStart = new PhaseStartData
        {
            Phase = phase,
            ActionEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 5000,
            PhaseEnd = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 6000,
            Round = 1
        };

        var exception = await Record.ExceptionAsync(() => manager.HandleMessageAsync(MessageType.PHASE_START, phaseStart));
        Assert.Null(exception);
    }

    [Fact]
    public void Initialize_CalculatesDistToArenaMap()
    {
        var config = new AIConfig { ServerUrl = "ws://localhost", Name = "Test" };
        var state = new ClientState
        {
            PlayerId = Guid.NewGuid(),
            MatchConfig = MatchConfig.Default,
            BoardConfig = new BoardConfig
            {
                Tiles = new List<Tile>
                {
                    new Tile { X = 0, Y = 0, Type = TileType.ARENA, Terrain = TerrainType.SAVANNA },
                    new Tile { X = 1, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
                    new Tile { X = 2, Y = 0, Type = TileType.NORMAL, Terrain = TerrainType.SAVANNA },
                },
                WaterRoutes = new List<List<Coordinate>>()
            }
        };

        var network = new ServerConnectionService(config);
        var manager = new GameManager(state, network, config, new GameStatisticsTracker(new AIConfig()));

        // Act
        manager.Initialize();

        // Assert
        Assert.True(SimGameState.DistToArenaMap.ContainsKey((0, 0)));
        Assert.True(SimGameState.DistToArenaMap.ContainsKey((1, 0)));
        Assert.True(SimGameState.DistToArenaMap.ContainsKey((2, 0)));
        Assert.Equal(0, SimGameState.DistToArenaMap[(0, 0)]);
        Assert.Equal(1, SimGameState.DistToArenaMap[(1, 0)]);
        Assert.Equal(2, SimGameState.DistToArenaMap[(2, 0)]);
    }
}
