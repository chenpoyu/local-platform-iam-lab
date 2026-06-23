using System.Security.Claims;
using LocalPlatform.IamLab.Api.Domain;

namespace LocalPlatform.IamLab.Api.Services;

public sealed class DemoIdentityMiddleware : IMiddleware
{
    public Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var catalog = context.RequestServices.GetRequiredService<IamCatalog>();
        var accountId = context.Request.Headers["X-Demo-Account"].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(accountId))
        {
            var account = catalog.FindAccount(accountId);
            if (account is not null)
            {
                var roleIds = catalog.AccountRoleAssignments
                    .Where(assignment => string.Equals(assignment.AccountId, account.Id, StringComparison.OrdinalIgnoreCase))
                    .Select(assignment => assignment.RoleId)
                    .Distinct(StringComparer.OrdinalIgnoreCase);

                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, account.Id),
                    new(ClaimTypes.Name, account.Username),
                    new("realm", account.RealmId),
                    new("account_type", account.Type.ToString())
                };

                claims.AddRange(roleIds.Select(roleId => new Claim(ClaimTypes.Role, roleId)));

                context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "DemoHeader"));
            }
        }

        return next(context);
    }
}
