using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.Subsonic.Controllers;

/// <summary>
/// Subsonic / OpenSubsonic REST endpoints, served under <c>/rest</c>. Subsonic
/// carries its own auth in query parameters, so the controller is anonymous to
/// Jellyfin and validates credentials itself (TODO: auth layer).
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("rest")]
[Produces("application/xml", "application/json")]
public class SubsonicController : ControllerBase
{
    /// <summary>Liveness check. Returns an empty OK envelope.</summary>
    [HttpGet("ping")]
    [HttpGet("ping.view")]
    [HttpPost("ping")]
    [HttpPost("ping.view")]
    public ContentResult Ping([FromQuery] string? f)
        => SubsonicResponse.Render(SubsonicResponse.Ok(), f);

    /// <summary>License status. Jellyfin has no Subsonic licensing, so always valid.</summary>
    [HttpGet("getLicense")]
    [HttpGet("getLicense.view")]
    public ContentResult GetLicense([FromQuery] string? f)
    {
        var license = SubsonicResponse.El(
            "license",
            new System.Xml.Linq.XAttribute("valid", "true"));
        return SubsonicResponse.Render(SubsonicResponse.Ok(license), f);
    }
}
