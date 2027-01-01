using System.Security.Claims;

namespace Nawah.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid Id(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);
}
