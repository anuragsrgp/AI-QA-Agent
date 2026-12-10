using Microsoft.AspNetCore.Mvc;

namespace AIQA.API.Controllers
{
    [ApiController]
    [Route("health")]
    public class HealthController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new
            {
                status = "Healthy",
                application = "AI QA Testing Agent",
                version = "1.0"
            });
        }
    }
}
