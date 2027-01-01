using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FinalQ.API.Extensions;
using FinalQ.Application.Account;
using FinalQ.Application.Students;
using FinalQ.Domain.Entities;

namespace FinalQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class AccountController(AccountService account, ProfileService profiles) : ControllerBase
{
    [HttpGet("me")]
    public Task<MeDto> Me(CancellationToken ct) =>
        account.MeAsync(User.Id(), ct);

    [HttpGet("me/profile")]
    public Task<StudentProfile> Profile(CancellationToken ct) =>
        profiles.GetAsync(User.Id(), ct);

    [HttpPatch("me/profile")]
    public Task<StudentProfile> Update(UpdateProfileRequest r, CancellationToken ct) =>
        profiles.UpdateAsync(User.Id(), r, ct);

    [HttpGet("me/export")]
    public Task<object> Export(CancellationToken ct) =>
        account.ExportAsync(User.Id(), ct);

    [EnableRateLimiting("auth")]
    [HttpDelete("me")]
    public async Task<IActionResult> Delete(DeleteAccountRequest r, CancellationToken ct)
    {
        await account.DeleteAsync(User.Id(), r, ct);
        return NoContent();
    }
}
