using PomomonServer.Services;

namespace PomomonServer.Tests
{
    public class BoardConfigValidatorTests
    {
        // Tests a valid board config
        [Fact]
        public void ParseAndValidate_ValidConfig()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": 0, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" }
              ],
              ""waterRoutes"": [
                [ { ""x"": 0, ""y"": 1 }, { ""x"": 1, ""y"": 0 } ]
              ]
            }";

            // Check for no errors
            var exception = Record.Exception(() => BoardConfigValidator.ParseAndValidate(json));
            Assert.Null(exception);

            var board = BoardConfigValidator.ParseAndValidate(json);
            Assert.NotNull(board);

            // Check for total 3 tiles
            Assert.Equal(3, board.Tiles.Count);

            // Check for neighbor via water route
            Assert.Contains((1, 0), board.GraphEdges[(0, 1)]);
            Assert.Contains((0, 1), board.GraphEdges[(1, 0)]);
        }

        [Fact]
        public void ParseAndValidate_EmptyTiles_ThrowsInvalidDataException()
        {
            string json = @"{ ""tiles"": [], ""waterRoutes"": [] }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("empty or invalid", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_DuplicateCoordinates_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 0, ""terrain"": ""FOREST"", ""type"": ""NORMAL"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": 0, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" }
              ],
              ""waterRoutes"": []
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("Duplicate tile", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_DisconnectedGraph_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": 0, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" },
                { ""x"": 5, ""y"": 5, ""terrain"": ""FOREST"", ""type"": ""NORMAL"" }
              ],
              ""waterRoutes"": []
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("no neighbors", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_InvalidWaterRoute_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": 0, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" }
              ],
              ""waterRoutes"": [
                [ { ""x"": 0, ""y"": 0 }, { ""x"": 9, ""y"": 9 } ]
              ]
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            // This now might fail on "shortest path" check first if (0,0) to (9,9) route doesn't have enough intermediate points.
            // Distance (0,0) to (9,9) is 18. Route has 2 points -> 1 step. 1 != 18.
            Assert.True(
                exception.Message.Contains("not the shortest path")
                    || exception.Message.Contains("Invalid water route")
            );
        }

        [Fact]
        public void ParseAndValidate_ShortWaterRoute_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": 0, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" }
              ],
              ""waterRoutes"": [
                [ { ""x"": 0, ""y"": 0 } ]
              ]
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("at least 2 coordinates", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_NoStartField_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""NORMAL"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""NORMAL"" },
                { ""x"": 1, ""y"": 0, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" }
              ],
              ""waterRoutes"": []
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("between 2 and 6 STARTFIELDs", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_TooManyStartFields_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": 0, ""terrain"": ""GLACIER"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": -1, ""terrain"": ""SWAMP"", ""type"": ""STARTFIELD"" },
                { ""x"": -1, ""y"": 1, ""terrain"": ""CANYON"", ""type"": ""STARTFIELD"" },
                { ""x"": -1, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": -1, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 2, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" }
              ],
              ""waterRoutes"": []
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("between 2 and 6 STARTFIELDs", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_NoArena_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" }
              ],
              ""waterRoutes"": [
                [ { ""x"": 0, ""y"": 0 }, { ""x"": 0, ""y"": 1 } ]
              ]
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("at least one ARENA", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_TooManySameTerrainNeighbors_ThrowsInvalidDataException()
        {
            // (0,0) neighbors: (1,0), (1,-1), (0,-1), (-1,0), (-1,1), (0,1)
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""SAVANNA"", ""type"": ""ARENA"" },
                { ""x"": 1, ""y"": -1, ""terrain"": ""SAVANNA"", ""type"": ""NORMAL"" }
              ],
              ""waterRoutes"": []
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("max 2 are allowed", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_WaterRouteCrossingLand_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 2, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" }
              ],
              ""waterRoutes"": [
                [ { ""x"": 0, ""y"": 0 }, { ""x"": 0, ""y"": 1 }, { ""x"": 0, ""y"": 2 } ]
              ]
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("passes through a land tile", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_WaterRouteNotShortest_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 2, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": 1, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" }
              ],
              ""waterRoutes"": [
                [ { ""x"": 0, ""y"": 0 }, { ""x"": 1, ""y"": 0 }, { ""x"": 2, ""y"": 0 }, { ""x"": 1, ""y"": 1 }, { ""x"": 0, ""y"": 2 } ]
              ]
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("not the shortest path", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_WaterRouteGap_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 2, ""y"": 0, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": 1, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" }
              ],
              ""waterRoutes"": [
                [ { ""x"": 0, ""y"": 0 }, { ""x"": 2, ""y"": 0 } ]
              ]
            }";
            // (0,0) to (2,0) is distance 2. Route has 2 points -> 1 step. 1 != 2.
            // But wait, distance 2 means we need 3 points.
            // If I provide 2 points, it fails "not the shortest path" check.
            // To test the "gap" check specifically, I need N points such that N-1 == distance,
            // but at least one step is not distance 1.

            json = @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 2, ""y"": 0, ""terrain"": ""FOREST"", ""type"": ""STARTFIELD"" },
                { ""x"": 1, ""y"": 1, ""terrain"": ""GLACIER"", ""type"": ""ARENA"" }
              ],
              ""waterRoutes"": [
                [ { ""x"": 0, ""y"": 0 }, { ""x"": 2, ""y"": 0 }, { ""x"": 2, ""y"": 0 } ]
              ]
            }";
            // distance (0,0) to (2,0) is 2. Route has 3 points -> 2 steps.
            // (0,0) to (2,0) is step distance 2. -> GAP.

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("has a gap", exception.Message);
        }
    }
}
