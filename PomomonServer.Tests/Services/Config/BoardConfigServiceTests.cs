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
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""NORMAL"" },
                { ""x"": 3, ""y"": 0, ""terrain"": ""GLACIER"", ""type"": ""NORMAL"" }
              ],
              ""waterRoutes"": [
                [ { ""x"": 0, ""y"": 1 }, { ""x"": 1, ""y"": 1 }, { ""x"": 3, ""y"": 0 } ]
              ]
            }";

            // Check for no errors
            var exception = Record.Exception(() => BoardConfigValidator.ParseAndValidate(json));
            Assert.Null(exception);

            var board = BoardConfigValidator.ParseAndValidate(json);
            Assert.NotNull(board);

            // Check for total 3 tiles
            Assert.Equal(3, board.Tiles.Count);

            // Check for normal tile neighbor
            Assert.Contains((0, 0), board.GraphEdges[(0, 1)]);

            // Check if water route is correct
            Assert.Contains((3, 0), board.GraphEdges[(0, 1)]);
            Assert.Contains((0, 1), board.GraphEdges[(3, 0)]);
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
                { ""x"": 0, ""y"": 0, ""terrain"": ""FOREST"", ""type"": ""NORMAL"" }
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
                { ""x"": 5, ""y"": 5, ""terrain"": ""FOREST"", ""type"": ""NORMAL"" }
              ],
              ""waterRoutes"": []
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("isolated tiles", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_InvalidWaterRoute_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" },
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""NORMAL"" }
              ],
              ""waterRoutes"": [
                [ { ""x"": 0, ""y"": 0 }, { ""x"": 9, ""y"": 9 } ]
              ]
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("Invalid water route", exception.Message);
        }

        [Fact]
        public void ParseAndValidate_ShortWaterRoute_ThrowsInvalidDataException()
        {
            string json =
                @"
            {
              ""tiles"": [
                { ""x"": 0, ""y"": 0, ""terrain"": ""SAVANNA"", ""type"": ""STARTFIELD"" }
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
                { ""x"": 0, ""y"": 1, ""terrain"": ""FOREST"", ""type"": ""NORMAL"" }
              ],
              ""waterRoutes"": []
            }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                BoardConfigValidator.ParseAndValidate(json)
            );
            Assert.Contains("at least one STARTFIELD", exception.Message);
        }
    }
}
