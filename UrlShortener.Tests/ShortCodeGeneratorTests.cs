using UrlShortener.Api.Services;

namespace UrlShortener.Tests;

public class ShortCodeGeneratorTests
{
    [Fact]
    public void Generate_ShouldReturnSixCharacters()
    {
        var generator = new ShortCodeGenerator();

        var result = generator.Generate();

        Assert.NotNull(result);
        Assert.Equal(6, result.Length);
    }


    [Fact]
    public void Generate_ShouldContainOnlyAllowedCharacters()
    {
        var generator = new ShortCodeGenerator();

        var result = generator.Generate();

        const string allowedCharacters =
            "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        Assert.All(result, character =>
        {
            Assert.Contains(character, allowedCharacters);
        });
    }

    [Fact]
    public void Generate_ShouldGenerateDifferentCodes()
    {
        var generator = new ShortCodeGenerator();

        var first = generator.Generate();
        var second = generator.Generate();

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Generate_ShouldGenerateCodesWithCorrectLength()
    {
        var generator = new ShortCodeGenerator();

        for (int i = 0; i < 1000; i++)
        {
            var result = generator.Generate();

            Assert.Equal(6, result.Length);
        }
    }



    [Fact]
    public void Generate_ShouldAlwaysUseAllowedCharacters()
    {
        var generator = new ShortCodeGenerator();

        const string allowedCharacters =
            "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        for (int i = 0; i < 1000; i++)
        {
            var result = generator.Generate();

            Assert.All(result, character =>
            {
                Assert.Contains(character, allowedCharacters);
            });
        }
    }
}