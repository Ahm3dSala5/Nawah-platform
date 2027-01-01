using System.Security.Claims;

namespace FinalQ.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid Id(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);
}
