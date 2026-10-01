using System;
using System.Collections.Generic;
using System.Text;
using UrlShortener.Api.Services;

namespace UrlShortener.Tests
{
    public class UrlValidatorTests
    {
        [Fact]
        public void IsValid_ShouldReturnTrue_ForHttpsUrl()
        {
            var validator = new UrlValidator();

            var result = validator.IsValid("https://google.com");

            Assert.True(result);
        }


        [Fact]
        public void IsValid_ShouldReturnTrue_ForHttpUrl()
        {
            var validator = new UrlValidator();

            var result = validator.IsValid("http://google.com");

            Assert.True(result);
        }

        [Fact]
        public void IsValid_ShouldReturnFalse_ForFtpUrl()
        {
            var validator = new UrlValidator();

            var result = validator.IsValid("ftp://google.com");

            Assert.False(result);
        }
    }
}
