using Microsoft.Extensions.Logging;
using Moq;
using PomomonServer.Tools;

namespace PomomonServer.Tests.Tools
{
    public class LogTests
    {
        [Fact]
        public void Log_Functions_CallGeneralLogger()
        {
            // Arrange
            var loggerMock = new Mock<ILogger>();
            var factoryMock = new Mock<ILoggerFactory>();
            factoryMock.Setup(f => f.CreateLogger(It.IsAny<string>())).Returns(loggerMock.Object);

            Log.Initialize(factoryMock.Object);

            // Act
            Log.Info("info");
            Log.Warning("warning");
            Log.Error("error");
            Log.Error("error ex", new Exception("test"));
            Log.Debug("debug");

            // Assert
            loggerMock.Verify(l => l.Log(LogLevel.Information, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), null, It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.AtLeastOnce);
            loggerMock.Verify(l => l.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), null, It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.AtLeastOnce);
            loggerMock.Verify(l => l.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), null, It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.AtLeastOnce);
            loggerMock.Verify(l => l.Log(LogLevel.Debug, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), null, It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.AtLeastOnce);
        }

        [Fact]
        public void ForContext_ReturnsLoggerFromFactory()
        {
            // Arrange
            var loggerMock = new Mock<ILogger<LogTests>>();
            var factoryMock = new Mock<ILoggerFactory>();
            factoryMock.Setup(f => f.CreateLogger(It.IsAny<string>())).Returns(loggerMock.Object);

            Log.Initialize(factoryMock.Object);

            // Act
            var logger = Log.ForContext<LogTests>();

            // Assert
            Assert.NotNull(logger);
        }
    }
}
