using PomomonServer.Services;
using Xunit;

namespace Pomomon.Tests
{
    public class BoardConfigServiceTests
    {
        private readonly BoardConfigService _service;

        public BoardConfigServiceTests()
        {
            _service = BoardConfigService.Instance;
            _service.ClearConfigs();
        }

        // Tests a valid board config
        [Fact]
        public void LoadBoardConfig_ValidConfig()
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
            var exception = Record.Exception(() => _service.LoadBoardConfigFromJson(json));
            Assert.Null(exception);

            var board = _service.GetAllConfigs().LastOrDefault();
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
        public void LoadBoardConfig_EmptyTiles()
        {
            string json = @"{ ""tiles"": [], ""waterRoutes"": [] }";

            var exception = Assert.Throws<InvalidDataException>(() =>
                _service.LoadBoardConfigFromJson(json)
            );
            Assert.Contains("empty or invalid", exception.Message);
        }

        [Fact]
        public void LoadBoardConfig_DuplicateCoordinates()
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
                _service.LoadBoardConfigFromJson(json)
            );
            Assert.Contains("Duplicate tile", exception.Message);
        }

        [Fact]
        public void LoadBoardConfig_DisconnectedGraph()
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
                _service.LoadBoardConfigFromJson(json)
            );
            Assert.Contains("isolated tiles", exception.Message);
        }

        [Fact]
        public void LoadBoardConfig_InvalidWaterRoute()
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
                _service.LoadBoardConfigFromJson(json)
            );
            Assert.Contains("invalid water route", exception.Message);
        }

        [Fact]
        public void LoadBoardConfig_ShortWaterRoute()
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
                _service.LoadBoardConfigFromJson(json)
            );
            Assert.Contains("at least 2 coordinates", exception.Message);
        }

        [Fact]
        public void LoadBoardConfig_NoStartField_ThrowsInvalidDataException()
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
                _service.LoadBoardConfigFromJson(json)
            );
            Assert.Contains("at least one STARTFIELD", exception.Message);
        }
    }
}
