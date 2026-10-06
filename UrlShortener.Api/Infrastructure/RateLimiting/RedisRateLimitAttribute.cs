namespace UrlShortener.Api.Infrastructure.RateLimiting
{
    [AttributeUsage(
    AttributeTargets.Method,
    AllowMultiple = false)]
    public sealed class RedisRateLimitAttribute : Attribute
    {
        public string PolicyName { get; }

        public RedisRateLimitAttribute(
            string policyName)
        {
            PolicyName = policyName;
        }
    }
}
