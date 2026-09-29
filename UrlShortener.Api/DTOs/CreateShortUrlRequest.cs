using System.ComponentModel.DataAnnotations;

namespace UrlShortener.Api.DTOs
{
    public class CreateShortUrlRequest
    {
        [Url (ErrorMessage ="A valid Url is required")]
        [Required(ErrorMessage = "URL is required")]
        public string Url { get; set; } = string.Empty;
    }
}
