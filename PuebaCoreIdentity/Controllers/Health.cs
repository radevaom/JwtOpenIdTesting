using Microsoft.AspNetCore.Mvc;

namespace PuebaCoreIdentity.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class Health : ControllerBase
    {
        [HttpGet(Name = "HealthCheck")]
        public IActionResult Get()
        {
            return Ok();
        }
    }
}
