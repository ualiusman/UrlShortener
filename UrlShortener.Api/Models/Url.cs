namespace UrlShortener.Api.Models
{
    public class Url
    {
        public int Id { get; set; }

        public string ShortCode { get; set; } = string.Empty;

        public string OriginalUrl { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime? ExpiresAt { get; set; }

        public ICollection<UrlClick> Clicks { get; set; } = new List<UrlClick>();
    }
}