using Moq;
using StackExchange.Redis;
using UrlShortener.Api.Services;

namespace UrlShortener.Tests
{
    public class RedisUrlCacheTests
    {
        private readonly Mock<IConnectionMultiplexer> _redisMock;
        private readonly Mock<IDatabase> _databaseMock;
        private readonly RedisUrlCache _cache;

        public RedisUrlCacheTests()
        {
            _redisMock = new Mock<IConnectionMultiplexer>();
            _databaseMock = new Mock<IDatabase>();

            _redisMock
                .Setup(x => x.GetDatabase(It.IsAny<int>(), It.IsAny<object?>()))
                .Returns(_databaseMock.Object);

            _cache = new RedisUrlCache(_redisMock.Object);
        }

        [Fact]
        public async Task GetAsync_ShouldReturnUrl_WhenKeyExists()
        {
            // Arrange
            var shortCode = "abc123";
            var expectedUrl = "https://example.com";

            _databaseMock
                .Setup(x => x.StringGetAsync(
                    "url:abc123",
                    It.IsAny<CommandFlags>()))
                .ReturnsAsync((RedisValue)expectedUrl);

            // Act
            var result = await _cache.GetAsync(shortCode);

            // Assert
            Assert.Equal(expectedUrl, result);

            _databaseMock.Verify(
                x => x.StringGetAsync(
                    "url:abc123",
                    It.IsAny<CommandFlags>()),
                Times.Once);
        }

        [Fact]
        public async Task GetAsync_ShouldReturnNull_WhenKeyDoesNotExist()
        {
            // Arrange
            var shortCode = "missing";

            _databaseMock
                .Setup(x => x.StringGetAsync(
                    "url:missing",
                    It.IsAny<CommandFlags>()))
                .ReturnsAsync(RedisValue.Null);

            // Act
            var result = await _cache.GetAsync(shortCode);

            // Assert
            Assert.Null(result);

            _databaseMock.Verify(
                x => x.StringGetAsync(
                    "url:missing",
                    It.IsAny<CommandFlags>()),
                Times.Once);
        }

     

        [Fact]
        public async Task RemoveAsync_ShouldDeleteKey()
        {
            // Arrange
            var shortCode = "abc123";

            _databaseMock
                .Setup(x => x.KeyDeleteAsync(
                    "abc123",
                    It.IsAny<CommandFlags>()))
                .ReturnsAsync(true);

            // Act
            await _cache.RemoveAsync(shortCode);

            // Assert
            _databaseMock.Verify(
                x => x.KeyDeleteAsync(
                    "abc123",
                    It.IsAny<CommandFlags>()),
                Times.Once);
        }
    }
}