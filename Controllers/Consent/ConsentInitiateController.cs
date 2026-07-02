using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Controllers.Callback;

namespace WEBABDMM2API.Controllers.Consent
{
    // [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    public class ConsentInitiateController : ControllerBase
    {
        private readonly ILogger<ConsentInitiateController> _logger;
        public ConsentInitiateController(ILogger<ConsentInitiateController> logger)
        {
            _logger = logger;
        }












    }
}
