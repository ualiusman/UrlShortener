using Moq;
using StackExchange.Redis;
using System.Text.Json;
using UrlShortener.Api.Infrastructure.Cache;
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

            var expectedUrl = new CachedUrl
            {
                Id = 1,
                ShortCode = shortCode,
                OriginalUrl = "https://example.com"
            };

            var json = JsonSerializer.Serialize(expectedUrl);

            _databaseMock
                .Setup(x => x.StringGetAsync(
                    "url:abc123",
                    It.IsAny<CommandFlags>()))
                .ReturnsAsync((RedisValue)json);

            // Act
            var result = await _cache.GetAsync(shortCode);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(expectedUrl.Id, result.Id);
            Assert.Equal(expectedUrl.ShortCode, result.ShortCode);
            Assert.Equal(expectedUrl.OriginalUrl, result.OriginalUrl);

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

     

       
    }
}