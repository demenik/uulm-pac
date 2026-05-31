using System.Collections.Concurrent;
using System.Net.WebSockets;
using Moq;
using PomomonServer.Ingame;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Ingame
{
    public class FightingPhaseTests
    {
        private readonly Mock<Session> _mockSession;
        private readonly IngameClass _ingame;

        public FightingPhaseTests()
        {
            var matchConfig = MatchConfig.Default;
            var boardConfig = BoardConfig.Default;
            _mockSession = new Mock<Session>(Guid.NewGuid(), matchConfig, boardConfig, 5);
            _ingame = new IngameClass(_mockSession.Object);
        }

        [Fact]
        public async Task CreateSortedAttackList_SortsByTeamSizeAscending()
        {
            // Arrange
            var phase = new FightingPhase(_ingame, _mockSession.Object);
            var player1Id = Guid.NewGuid();
            var player2Id = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var player1 = CreateTestPlayer(player1Id);
            var player2 = CreateTestPlayer(player2Id);

            // Player 1 has 3 Poms at (1, 1)
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1Id,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1Id,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1Id,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );

            // Player 2 has 1 Pom at (1, 1)
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player2Id,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );

            // Target must have at least one Pom for the attack to be valid
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = targetId,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );

            // Collect attacks
            await phase.HandleMessageAsync(
                player1,
                new PomFightData
                {
                    Attacks = new List<FightRequestEntry>
                    {
                        new FightRequestEntry
                        {
                            Target = targetId,
                            X = 1,
                            Y = 1,
                        },
                    },
                }
            );

            await phase.HandleMessageAsync(
                player2,
                new PomFightData
                {
                    Attacks = new List<FightRequestEntry>
                    {
                        new FightRequestEntry
                        {
                            Target = targetId,
                            X = 1,
                            Y = 1,
                        },
                    },
                }
            );

            // Act - Fetch the sorted list before the timer clears it
            var method = typeof(FightingPhase).GetMethod(
                "CreateSortedAttackList",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
            var result = (List<AttackEntry>?)method?.Invoke(phase, null);

            await phase.OnTimerExpiredAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);
            Assert.Equal(player2Id, result[0].Attacker); // Player 2 (1 Pom) must be first
            Assert.Equal(player1Id, result[1].Attacker); // Player 1 (3 Poms) must be second
        }

        [Fact]
        public async Task CreateSortedAttackList_HandlesMultipleTerritoriesSeparately()
        {
            // Arrange
            var phase = new FightingPhase(_ingame, _mockSession.Object);

            var player1Id = Guid.NewGuid();
            var player2Id = Guid.NewGuid();
            var targetId = Guid.NewGuid();

            var player1 = CreateTestPlayer(player1Id);
            var player2 = CreateTestPlayer(player2Id);

            // Territory A (1,1): Player 1 (2 Poms), Player 2 (1 Pom) -> Player 2 goes first
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1Id,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1Id,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player2Id,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );

            // Territory B (2,2): Player 1 (1 Pom), Player 2 (2 Poms) -> Player 1 goes first
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1Id,
                    X = 2,
                    Y = 2,
                    Type = PomType.FIRE,
                }
            );
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player2Id,
                    X = 2,
                    Y = 2,
                    Type = PomType.FIRE,
                }
            );
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player2Id,
                    X = 2,
                    Y = 2,
                    Type = PomType.FIRE,
                }
            );

            // Target has Poms in both territories for validation
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = targetId,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = targetId,
                    X = 2,
                    Y = 2,
                    Type = PomType.FIRE,
                }
            );

            await phase.HandleMessageAsync(
                player1,
                new PomFightData
                {
                    Attacks = new List<FightRequestEntry>
                    {
                        new FightRequestEntry
                        {
                            Target = targetId,
                            X = 1,
                            Y = 1,
                        },
                        new FightRequestEntry
                        {
                            Target = targetId,
                            X = 2,
                            Y = 2,
                        },
                    },
                }
            );

            await phase.HandleMessageAsync(
                player2,
                new PomFightData
                {
                    Attacks = new List<FightRequestEntry>
                    {
                        new FightRequestEntry
                        {
                            Target = targetId,
                            X = 1,
                            Y = 1,
                        },
                        new FightRequestEntry
                        {
                            Target = targetId,
                            X = 2,
                            Y = 2,
                        },
                    },
                }
            );

            // Act - Fetch the sorted list before the timer clears it
            var method = typeof(FightingPhase).GetMethod(
                "CreateSortedAttackList",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
            var result = (List<AttackEntry>?)method?.Invoke(phase, null);

            await phase.OnTimerExpiredAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(4, result.Count);

            var territory1Attacks = result.Where(a => a.X == 1 && a.Y == 1).ToList();
            Assert.Equal(player2Id, territory1Attacks[0].Attacker);
            Assert.Equal(player1Id, territory1Attacks[1].Attacker);

            var territory2Attacks = result.Where(a => a.X == 2 && a.Y == 2).ToList();
            Assert.Equal(player1Id, territory2Attacks[0].Attacker);
            Assert.Equal(player2Id, territory2Attacks[1].Attacker);
        }

        [Fact]
        public async Task HandleMessageAsync_RejectsAttack_WhenTargetHasNoPomsOnTerritory()
        {
            // Arrange
            var phase = new FightingPhase(_ingame, _mockSession.Object);
            var attackerId = Guid.NewGuid();
            var targetId = Guid.NewGuid();
            var attacker = CreateTestPlayer(attackerId);

            // Attacker has 1 Pom at (1, 1)
            _ingame.Board.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = attackerId,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );

            // Target has NO Poms at (1, 1)

            // Act & Assert
            await Assert.ThrowsAsync<ProtocolViolationException>(() =>
                phase.HandleMessageAsync(
                    attacker,
                    new PomFightData
                    {
                        Attacks = new List<FightRequestEntry>
                        {
                            new FightRequestEntry
                            {
                                Target = targetId,
                                X = 1,
                                Y = 1,
                            },
                        },
                    }
                )
            );
        }

        [Fact]
        public async Task OnTimerExpiredAsync_SkipsFightsForDefeatedPlayers()
        {
            // Arrange
            var phase = new FightingPhase(_ingame, _mockSession.Object);
            var player1Id = Guid.NewGuid();
            var player2Id = Guid.NewGuid();
            var player3Id = Guid.NewGuid();

            var player1 = CreateTestPlayer(player1Id);
            var player2 = CreateTestPlayer(player2Id);
            var player3 = CreateTestPlayer(player3Id);

            // Setup board: all at (1,1)
            _ingame.Board.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = player1Id, X = 1, Y = 1, Type = PomType.FIRE });
            _ingame.Board.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = player2Id, X = 1, Y = 1, Type = PomType.FIRE });
            _ingame.Board.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = player2Id, X = 1, Y = 1, Type = PomType.FIRE });
            _ingame.Board.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = player3Id, X = 1, Y = 1, Type = PomType.FIRE });

            // P1 (size 1) attacks P2 (size 2). P1 goes first because of team size ascending sort.
            _mockSession.Object.MatchConfig.Battles.CalculationConstants.BattleIntensity = 100f;

            // Add players to ingame
            var ingamePlayersField = typeof(IngameClass).GetField(
                "_ingamePlayers",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
            var ingamePlayers =
                (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(_ingame)!;
            ingamePlayers.TryAdd(player1Id, player1);
            ingamePlayers.TryAdd(player2Id, player2);
            ingamePlayers.TryAdd(player3Id, player3);

            await phase.HandleMessageAsync(player1, new PomFightData
            {
                Attacks =
                [
                    new FightRequestEntry
                    {
                        Target = player2Id,
                        X = 1,
                        Y = 1
                    }
                ]
            });

            await phase.HandleMessageAsync(player2, new PomFightData
            {
                Attacks =
                [
                    new FightRequestEntry
                    {
                        Target = player3Id,
                        X = 1,
                        Y = 1
                    }
                ]
            });

            // Act
            await phase.OnTimerExpiredAsync();

            // Assert
            Assert.Equal(0, _ingame.Board.GetPomCount(player2Id));

            Assert.Equal(1, _ingame.Board.GetPomCount(player3Id));
        }

        [Fact]
        public async Task HandleMessageAsync_RejectsAttack_OnInvalidTile()
        {
            // Arrange
            var phase = new FightingPhase(_ingame, _mockSession.Object);
            var attacker = CreateTestPlayer(Guid.NewGuid());

            // Act & Assert
            await Assert.ThrowsAsync<ProtocolViolationException>(() =>
                phase.HandleMessageAsync(attacker, new PomFightData
                {
                    Attacks = [new FightRequestEntry { X = 99, Y = 99, Target = Guid.NewGuid() }]
                })
            );
        }

        [Fact]
        public async Task HandleMessageAsync_RejectsAttack_OnSelf()
        {
            // Arrange
            var phase = new FightingPhase(_ingame, _mockSession.Object);
            var attackerId = Guid.NewGuid();
            var attacker = CreateTestPlayer(attackerId);

            // Act & Assert
            await Assert.ThrowsAsync<ProtocolViolationException>(() =>
                phase.HandleMessageAsync(attacker, new PomFightData
                {
                    Attacks = [
                        new FightRequestEntry
                        {
                            X = 0,
                            Y = 0,
                            Target = attackerId
                        }
                    ]
                })
            );
        }

        [Fact]
        public async Task HandleMessageAsync_RejectsDuplicateAttacks_InOneMessage()
        {
            // Arrange
            var phase = new FightingPhase(_ingame, _mockSession.Object);
            var attackerId = Guid.NewGuid();
            var attacker = CreateTestPlayer(attackerId);

            // Act & Assert
            await Assert.ThrowsAsync<ProtocolViolationException>(() =>
                phase.HandleMessageAsync(attacker, new PomFightData
                {
                    Attacks = [
                        new FightRequestEntry
                        {
                            X = 0,
                            Y = 0,
                            Target = Guid.NewGuid()
                        },
                        new FightRequestEntry
                        {
                            X = 0,
                            Y = 0,
                            Target = Guid.NewGuid()
                        }
                    ]
                })
            );
        }

        [Fact]
        public async Task HandleMessageAsync_RejectsAttack_WithNoTroops()
        {
            // Arrange
            var phase = new FightingPhase(_ingame, _mockSession.Object);
            var attacker = CreateTestPlayer(Guid.NewGuid());

            // Act & Assert
            await Assert.ThrowsAsync<ProtocolViolationException>(() =>
                phase.HandleMessageAsync(attacker, new PomFightData
                {
                    Attacks = [new FightRequestEntry { X = 0, Y = 0, Target = Guid.NewGuid() }]
                })
            );
        }

        private IngamePlayer CreateTestPlayer(Guid id)
        {
            // We use a placeholder WebSocket to satisfy the constructor, but we don't use it.
            // Since we don't call SendAsync in these specific tests, it won't throw.
            var client = new ConnectedClient(
                id,
                Guid.NewGuid(),
                "TestPlayer",
                PlayerRole.PLAYER,
                new Mock<WebSocket>().Object,
                Helpers.CreateTestSessionManager()
            );
            return new IngamePlayer(client);
        }
    }
}
