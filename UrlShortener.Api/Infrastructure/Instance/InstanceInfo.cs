namespace UrlShortener.Api.Infrastructure.Instance
{
    public class InstanceInfo
    {
        public string InstanceId { get; }

        public InstanceInfo()
        {
            InstanceId =
                Environment.GetEnvironmentVariable("INSTANCE_ID")
                ?? Environment.MachineName;
        }
    }
}
