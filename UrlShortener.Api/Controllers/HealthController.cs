using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using UrlShortener.Api.Infrastructure.Instance;

namespace UrlShortener.Api.Controllers
{
    [Route("health")]
    [ApiController]
    public class HealthController : ControllerBase
    {
        private readonly InstanceInfo _instanceInfo;

        public HealthController(InstanceInfo instanceInfo)
        {
            _instanceInfo = instanceInfo;
        }

        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new
            {
                status = "healthy",
                instance = _instanceInfo
            });

        }
    }

}
