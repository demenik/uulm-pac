using System.Text.Encodings.Web;
using System.Text.Json;
using PomomonServer.Models;
using Xunit;

namespace PomomonServer.Tests
{
    public class MessageSerializationTests
    {
        // Helper method to serialize messages consistently
        private static string SerializeMessage<T>(T payload)
        {
            var message = payload.UncheckedToMessage();
            var options = new JsonSerializerOptions
            {
                // Encodes with \ instead of unicode-escape-sequences
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };
            return JsonSerializer.Serialize(message, options);
        }

        // ==========================
        // Connection & Lobby Tests
        // ==========================

        [Fact]
        public void ReconnectData_ShouldSerializeCorrectly()
        {
            var data = new ReconnectData
            {
                PlayerId = Guid.NewGuid(),
                SessionId = Guid.NewGuid(),
                ReconnectToken = Guid.NewGuid(),
            };
            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"RECONNECT\"", json);
        }

        [Fact]
        public void GameStartData_ShouldSerializeCorrectly()
        {
            var data = new GameStartData();
            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"GAME_START\"", json);
        }

        // ==========================
        // Game Logic Tests
        // ==========================

        [Fact]
        public void PhaseStartData_ShouldSerializeCorrectly()
        {
            var data = new PhaseStartData
            {
                Phase = PhaseType.SUPPLY_PHASE,
                ActionEnd = 1620000000000,
                PhaseEnd = 1620000050000,
                Round = 1,
            };

            var json = SerializeMessage(data);

            Assert.Contains("\"messageType\":\"PHASE_START\"", json);
            Assert.Contains("\"phase\":\"SUPPLY_PHASE\"", json); // Enum string check
            Assert.Contains("\"actionEnd\":1620000000000", json);
            Assert.Contains("\"round\":1", json);
        }

        [Fact]
        public void SupplyUpdateData_ShouldSerializeCorrectly()
        {
            var data = new SupplyUpdateData
            {
                Poms = new List<Pom>(),
                BerriesAmount = new List<BerryInfo>
                {
                    new BerryInfo
                    {
                        PlayerId = Guid.NewGuid(),
                        Spent = 5,
                        Gained = 10,
                        Total = 15,
                    },
                },
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"SUPPLY_UPDATE\"", json);
            Assert.Contains("\"berriesAmount\":[", json);
            Assert.Contains("\"spent\":5", json);
        }

        [Fact]
        public void PlaceUpdateData_ShouldSerializeCorrectly()
        {
            var data = new PlaceUpdateData
            {
                Poms = new List<Pom>
                {
                    new Pom
                    {
                        PomId = Guid.NewGuid(),
                        OwnerId = Guid.NewGuid(),
                        Type = PomType.PLANT,
                        X = 2,
                        Y = 3,
                        Fed = true,
                    },
                },
                BerriesAmount = new List<BerryInfo>(),
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"PLACE_UPDATE\"", json);
            Assert.Contains("\"type\":\"PLANT\"", json); // Enum string check
            Assert.Contains("\"x\":2", json);
        }

        [Fact]
        public void PomPlacementData_ShouldSerializeCorrectly()
        {
            var data = new PomPlacementData
            {
                Placements = new List<PlacementEntry>
                {
                    new PlacementEntry
                    {
                        X = 0,
                        Y = 0,
                        Amount = new PomAmount
                        {
                            Fire = 1,
                            Water = 0,
                            Plant = 2,
                        },
                    },
                },
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"POM_PLACEMENT\"", json);
            // Checking specific uppercase keys required by the protocol
            Assert.Contains("\"FIRE\":1", json);
            Assert.Contains("\"WATER\":0", json);
            Assert.Contains("\"PLANT\":2", json);
        }

        [Fact]
        public void MoveUpdateData_ShouldSerializeCorrectly()
        {
            var data = new MoveUpdateData
            {
                Poms = new List<Pom>(),
                BerriesAmount = new List<BerryInfo>(),
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"MOVE_UPDATE\"", json);
        }

        [Fact]
        public void PomMovementData_ShouldSerializeCorrectly()
        {
            var data = new PomMovementData
            {
                Moves = new List<MoveEntry>
                {
                    new MoveEntry
                    {
                        PomId = Guid.NewGuid(),
                        From = new Coordinate { X = 0, Y = 0 },
                        To = new Coordinate { X = 1, Y = 1 },
                        WaterRoute = true,
                    },
                },
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"POM_MOVEMENT\"", json);
            Assert.Contains("\"waterRoute\":true", json);
            Assert.Contains("\"from\":{", json);
            Assert.Contains("\"to\":{", json);
        }

        [Fact]
        public void FightUpdateData_ShouldSerializeCorrectly()
        {
            var data = new FightUpdateData
            {
                Attacks = new List<AttackEntry>
                {
                    new AttackEntry
                    {
                        Attacker = Guid.NewGuid(),
                        Target = Guid.NewGuid(),
                        X = 5,
                        Y = 5,
                        Poms = new List<Guid> { Guid.NewGuid() },
                    },
                },
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"FIGHT_UPDATE\"", json);
            Assert.Contains("\"attacker\":\"", json);
            Assert.Contains("\"poms\":[\"", json);
        }

        [Fact]
        public void PomFightData_ShouldSerializeCorrectly()
        {
            var data = new PomFightData
            {
                Attacks = new List<FightRequestEntry>
                {
                    new FightRequestEntry
                    {
                        Target = Guid.NewGuid(),
                        X = 2,
                        Y = 2,
                    },
                },
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"POM_FIGHT\"", json);
            Assert.Contains("\"target\":\"", json);
        }

        [Fact]
        public void EndMessageData_ShouldSerializeCorrectly()
        {
            var data = new EndMessageData
            {
                Poms = new List<Pom>(),
                Territory = new List<Territory>
                {
                    new Territory
                    {
                        OwnerId = null,
                        X = 1,
                        Y = 1,
                    }, // Testing nullable Guid
                },
                EliminatedPlayers = new List<Guid> { Guid.NewGuid() },
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"END_MESSAGE\"", json);
            Assert.Contains("\"ownerId\":null", json); // Check for unclaimed territory
            Assert.Contains("\"eliminatedPlayers\":[\"", json);
        }

        [Fact]
        public void GameStateData_ShouldSerializeCorrectly()
        {
            var data = new GameStateData
            {
                Players = new List<GameStatePlayer>
                {
                    new GameStatePlayer { PlayerId = Guid.NewGuid(), Berries = 27 },
                },
                Poms = new List<Pom>(),
                Territory = new List<Territory>(),
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"GAMESTATE\"", json);
            Assert.Contains("\"berries\":27", json);
        }

        [Fact]
        public void VictoryData_ShouldSerializeCorrectly()
        {
            var p1Id = Guid.NewGuid();
            var data = new VictoryData
            {
                PomomonArenaChampion = p1Id,
                WinReason = WinReason.ALL_ARENAS_CONTROLLED,
                PlayerStats = new List<PlayerStats>(),
                RoundStats = new Dictionary<string, Dictionary<Guid, RoundPlayerSnapshot>>
                {
                    {
                        "1",
                        new Dictionary<Guid, RoundPlayerSnapshot>
                        {
                            {
                                p1Id,
                                new RoundPlayerSnapshot { BerryCount = 10 }
                            },
                        }
                    },
                },
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"VICTORY\"", json);
            Assert.Contains("\"winReason\":\"ALL_ARENAS_CONTROLLED\"", json); // Enum check
            Assert.Contains("\"roundStats\":{\"1\":{", json); // Nested Dictionary check
        }

        // ==========================
        // Error Messages Tests
        // ==========================

        [Fact]
        public void ErrorData_ShouldSerializeCorrectly()
        {
            var data = new ErrorData
            {
                Reason = "Invalid move.",
                Code = ErrorCode.INVALID_MOVE_NON_ADJACENT,
            };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"ERROR\"", json);
            Assert.Contains("\"code\":\"INVALID_MOVE_NON_ADJACENT\"", json); // Enum string check
            Assert.Contains("\"reason\":\"Invalid move.\"", json);
        }

        [Fact]
        public void InvalidMessageData_ShouldSerializeCorrectly()
        {
            var data = new InvalidMessageData { InvalidMessage = "{\"messageType\":\"BROKEN\"}" };

            var json = SerializeMessage(data);
            Assert.Contains("\"messageType\":\"INVALID_MESSAGE\"", json);
            // Ensures the broken JSON string is properly escaped
            Assert.Contains("\"invalidMessage\":\"{\\\"messageType\\\":\\\"BROKEN\\\"}\"", json);
        }
    }
}
