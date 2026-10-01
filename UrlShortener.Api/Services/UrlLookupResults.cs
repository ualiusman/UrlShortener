using UrlShortener.Api.Models;

namespace UrlShortener.Api.Services
{
	public enum UrlLookupStatus
	{
		Found,
		NotFound,
		Expired
	}


	public class UrlLookupResult
	{
		public UrlLookupStatus Status { get; set; }

		public Url? Url { get; set; }
	}
}
