namespace UrlShortener.Api.Services
{
    public class UrlValidator
    {
        public bool IsValid(string url)
        {
            if(string.IsNullOrWhiteSpace(url)) return false;

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;

            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
        }
    }
}
