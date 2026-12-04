using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Notaries;

[ApiController]
[Route("api/notaries")]
public class NotariesController : ControllerBase
{
    /**
     * Retourne tout les notaires vérifiés.
     *
     */
    [HttpGet("")]
    public Task<IActionResult> GetAllNotariesAsync()
    {
        return null;
    }

    [HttpGet("{id}")]
    public Task<IActionResult> GetNotaryByIdAsync(string id)
    {
        return new Task<IActionResult>(BadRequest);
    }
}