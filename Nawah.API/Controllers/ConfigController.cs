using Microsoft.AspNetCore.Mvc;
using Nawah.Application.Common;

namespace Nawah.API.Controllers;

// Public settings the web interface needs before anyone signs in.
[ApiController]
[Route("api/config")]
public class ConfigController(AppOptions app, SubscriptionOptions subscription) : ControllerBase
{
    [HttpGet]
    public object Get() =>
        new { app.GoogleClientId, subscription.PriceEgp, subscription.Pro, subscription.Free };
}
