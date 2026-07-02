using IngestionService.Services;
using Microsoft.AspNetCore.Mvc;

namespace IngestionService.Controllers
{
    [ApiController]
    [Route("api/keys")]
    public class KeyController : ControllerBase
    {
        private readonly RsaKeyService _rsaKeyService;

        public KeyController(RsaKeyService rsaKeyService)
        {
            _rsaKeyService = rsaKeyService;
        }

        [HttpGet("public")]
        public IActionResult GetPublicKey() => Ok(_rsaKeyService.PublicKeyXml);
    }
}
