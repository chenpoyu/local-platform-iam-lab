using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using LocalPlatform.IamLab.Api.Data;
using LocalPlatform.IamLab.Api.Domain;
using LocalPlatform.IamLab.Api.Services;
using Scalar.AspNetCore;

// Local labs are often run from external or synced volumes. On some macOS
// volumes FSEvents can recurse while ASP.NET watches config files, so disable
// reload-on-change before the host builder is created.
AppContext.SetSwitch("Microsoft.Extensions.FileProviders.Physical.UsePollingFileWatcher", true);
Environment.SetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER", "1");
Environment.SetEnvironmentVariable("DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE", "false");

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.WriteIndented = builder.Environment.IsDevelopment();
});

builder.Services.AddOpenApi("v1", options =>
{
    options.AddDocumentTransformer((document, context, _) =>
    {
        document.Info.Title = "Local Platform IAM Lab API";
        document.Info.Description = "Public-safe IAM/RDBAC lab API with Keycloak integration and an in-memory admin console.";
        return Task.CompletedTask;
    });
});

builder.Services.AddSingleton(SeedData.Create());
builder.Services.AddSingleton<AuthorizationEvaluator>();
builder.Services.AddTransient<DemoIdentityMiddleware>();

var app = builder.Build();

app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value;
    if (string.Equals(path, "/admin", StringComparison.OrdinalIgnoreCase)
        || string.Equals(path, "/admin/", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/admin/index.html");
        return;
    }

    await next(context);
});

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapOpenApi();
app.MapScalarApiReference();

app.UseMiddleware<DemoIdentityMiddleware>();

app.MapGet("/", () => Results.Ok(new
{
    name = "Local Platform IAM Lab",
    description = "Public-safe .NET IAM/RDBAC reference API with demo seed data.",
    endpoints = new[]
    {
        "/healthz",
        "/api/catalog",
        "/api/accounts",
        "/api/roles",
        "/api/permissions",
        "/api/relationships/account-roles",
        "/api/relationships/role-permissions",
        "/api/admin/overview",
        "/admin/",
        "/swagger",
        "/api/access/evaluate",
        "/api/me"
    }
}));

app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));

var api = app.MapGroup("/api");

api.MapGet("/catalog", (IamCatalog catalog) => Results.Ok(new
{
    catalog.Realms,
    catalog.Clients,
    catalog.Tenants,
    accounts = catalog.Accounts.Count,
    roles = catalog.Roles.Count,
    permissions = catalog.Permissions.Count,
    accountRoleAssignments = catalog.AccountRoleAssignments.Count,
    rolePermissionGrants = catalog.RolePermissionGrants.Count,
    resourceRelationships = catalog.AccountResourceRelationships.Count
}));

api.MapGet("/realms", (IamCatalog catalog) => Results.Ok(catalog.Realms));
api.MapGet("/clients", (IamCatalog catalog) => Results.Ok(catalog.Clients));
api.MapGet("/tenants", (IamCatalog catalog) => Results.Ok(catalog.Tenants));
api.MapGet("/accounts", (IamCatalog catalog) => Results.Ok(catalog.Accounts));

api.MapGet("/accounts/{accountId}", (string accountId, IamCatalog catalog, AuthorizationEvaluator evaluator) =>
{
    var account = catalog.FindAccount(accountId);

    return account is null
        ? Results.NotFound(new { message = "Account was not found.", accountId })
        : Results.Ok(new
        {
            account,
            roles = evaluator.GetAssignedRoles(account.Id),
            effectivePermissions = evaluator.GetEffectivePermissions(account.Id)
        });
});

api.MapGet("/roles", (IamCatalog catalog) => Results.Ok(catalog.Roles));
api.MapGet("/permissions", (IamCatalog catalog) => Results.Ok(catalog.Permissions));

api.MapGet("/relationships/account-roles", (IamCatalog catalog) => Results.Ok(catalog.AccountRoleAssignments));
api.MapGet("/relationships/role-permissions", (IamCatalog catalog) => Results.Ok(catalog.RolePermissionGrants));
api.MapGet("/relationships/account-resources", (IamCatalog catalog) => Results.Ok(catalog.AccountResourceRelationships));

api.MapGet("/integration/keycloak", (IConfiguration configuration) =>
{
    var realm = configuration["IamLab:Keycloak:Realm"] ?? "local-platform";
    var authority = configuration["IamLab:Keycloak:Authority"] ?? "http://keycloak:8080/realms/local-platform";
    var externalAuthority = configuration["IamLab:Keycloak:ExternalAuthority"] ?? "http://localhost:18080/realms/local-platform";

    return Results.Ok(new
    {
        realm,
        authority,
        externalAuthority,
        publicClientId = configuration["IamLab:Keycloak:PublicClientId"] ?? "local-platform-spa",
        cliClientId = configuration["IamLab:Keycloak:CliClientId"] ?? "iam-api-cli",
        metadata = $"{externalAuthority}/.well-known/openid-configuration",
        tokenEndpoint = $"{externalAuthority}/protocol/openid-connect/token",
        accountConsole = $"{externalAuthority}/account"
    });
});

api.MapPost("/access/evaluate", (AccessEvaluationRequest request, AuthorizationEvaluator evaluator) =>
{
    var result = evaluator.Evaluate(request);
    return Results.Ok(result);
});

api.MapPost("/access/check-current", (AccessCheckRequest request, HttpContext http, AuthorizationEvaluator evaluator) =>
{
    var accountId = http.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (string.IsNullOrWhiteSpace(accountId))
    {
        return Results.Unauthorized();
    }

    var evaluation = evaluator.Evaluate(new AccessEvaluationRequest(
        accountId,
        request.PermissionId,
        request.Resource,
        request.Action,
        request.TenantId,
        request.ResourceType,
        request.ResourceId));

    return Results.Ok(evaluation);
});

api.MapGet("/me", (HttpContext http, IamCatalog catalog, AuthorizationEvaluator evaluator, string? tenantId) =>
{
    var accountId = http.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (string.IsNullOrWhiteSpace(accountId))
    {
        return Results.Unauthorized();
    }

    var account = catalog.FindAccount(accountId);
    return account is null
        ? Results.Unauthorized()
        : Results.Ok(new
        {
            account,
            tenantId,
            roles = evaluator.GetAssignedRoles(account.Id, tenantId),
            effectivePermissions = evaluator.GetEffectivePermissions(account.Id, tenantId)
        });
});

var admin = api.MapGroup("/admin").WithTags("Lab Admin");

admin.MapGet("/overview", (IamCatalog catalog, AuthorizationEvaluator evaluator, IConfiguration configuration) =>
    Results.Ok(CreateAdminOverview(catalog, evaluator, configuration)));

admin.MapGet("/accounts", (IamCatalog catalog, AuthorizationEvaluator evaluator) =>
    Results.Ok(catalog.Accounts.Select(account => CreateAdminAccountView(account, catalog, evaluator))));

admin.MapGet("/accounts/{accountId}", (string accountId, IamCatalog catalog, AuthorizationEvaluator evaluator) =>
{
    var account = catalog.FindAccount(accountId);
    return account is null
        ? Results.NotFound(new { message = "Account was not found.", accountId })
        : Results.Ok(CreateAdminAccountView(account, catalog, evaluator));
});

admin.MapPatch("/accounts/{accountId}", (string accountId, UpdateAccountRequest request, IamCatalog catalog, AuthorizationEvaluator evaluator) =>
{
    var account = catalog.UpdateAccount(accountId, request);
    return account is null
        ? Results.NotFound(new { message = "Account was not found.", accountId })
        : Results.Ok(CreateAdminAccountView(account, catalog, evaluator));
});

admin.MapPut("/role-assignments", (UpsertRoleAssignmentRequest request, IamCatalog catalog) =>
{
    if (string.IsNullOrWhiteSpace(request.AccountId) || string.IsNullOrWhiteSpace(request.RoleId))
    {
        return Results.BadRequest(new { message = "accountId and roleId are required." });
    }

    var assignment = catalog.UpsertRoleAssignment(request);
    return assignment is null
        ? Results.NotFound(new { message = "Account or role was not found.", request.AccountId, request.RoleId })
        : Results.Ok(assignment);
});

admin.MapPost("/role-assignments/delete", (DeleteRoleAssignmentRequest request, IamCatalog catalog) =>
{
    if (string.IsNullOrWhiteSpace(request.AccountId) || string.IsNullOrWhiteSpace(request.RoleId))
    {
        return Results.BadRequest(new { message = "accountId and roleId are required." });
    }

    var deleted = catalog.DeleteRoleAssignment(request);
    return deleted
        ? Results.Ok(new { deleted = true })
        : Results.NotFound(new { deleted = false, message = "Assignment was not found." });
});

admin.MapPut("/resource-relationships", (UpsertResourceRelationshipRequest request, IamCatalog catalog) =>
{
    if (string.IsNullOrWhiteSpace(request.AccountId)
        || string.IsNullOrWhiteSpace(request.Relation)
        || string.IsNullOrWhiteSpace(request.TenantId)
        || string.IsNullOrWhiteSpace(request.ResourceType)
        || string.IsNullOrWhiteSpace(request.ResourceId))
    {
        return Results.BadRequest(new { message = "accountId, relation, tenantId, resourceType, and resourceId are required." });
    }

    var relationship = catalog.UpsertResourceRelationship(request);
    return relationship is null
        ? Results.NotFound(new { message = "Account was not found.", request.AccountId })
        : Results.Ok(relationship);
});

admin.MapPost("/resource-relationships/delete", (DeleteResourceRelationshipRequest request, IamCatalog catalog) =>
{
    if (string.IsNullOrWhiteSpace(request.AccountId)
        || string.IsNullOrWhiteSpace(request.Relation)
        || string.IsNullOrWhiteSpace(request.TenantId)
        || string.IsNullOrWhiteSpace(request.ResourceType)
        || string.IsNullOrWhiteSpace(request.ResourceId))
    {
        return Results.BadRequest(new { message = "accountId, relation, tenantId, resourceType, and resourceId are required." });
    }

    var deleted = catalog.DeleteResourceRelationship(request);
    return deleted
        ? Results.Ok(new { deleted = true })
        : Results.NotFound(new { deleted = false, message = "Relationship was not found." });
});

admin.MapPost("/reset", (IamCatalog catalog) =>
{
    catalog.ReplaceWith(SeedData.Create());
    return Results.Ok(new { reset = true, profile = "public-demo" });
});

app.Run();

static object CreateAdminOverview(IamCatalog catalog, AuthorizationEvaluator evaluator, IConfiguration configuration)
{
    var keycloak = CreateKeycloakMetadata(configuration);
    var scenarioRequests = new[]
    {
        new AccessEvaluationRequest("teacher-amy", "learning.classes.manage", TenantId: "academy-north", ResourceType: "class", ResourceId: "class-math-101"),
        new AccessEvaluationRequest("teacher-amy", "learning.classes.manage", TenantId: "academy-north", ResourceType: "class", ResourceId: "class-science-201"),
        new AccessEvaluationRequest("parent-lee", "learning.students.read", TenantId: "academy-north", ResourceType: "student", ResourceId: "student-001"),
        new AccessEvaluationRequest("academy-owner", "identity.accounts.manage", TenantId: "academy-north")
    };

    return new
    {
        summary = new
        {
            realms = catalog.Realms.Count,
            clients = catalog.Clients.Count,
            tenants = catalog.Tenants.Count,
            accounts = catalog.Accounts.Count,
            roles = catalog.Roles.Count,
            permissions = catalog.Permissions.Count,
            assignments = catalog.AccountRoleAssignments.Count,
            relationships = catalog.AccountResourceRelationships.Count
        },
        keycloak,
        accounts = catalog.Accounts.Select(account => CreateAdminAccountView(account, catalog, evaluator)).ToArray(),
        roles = catalog.Roles,
        permissions = catalog.Permissions,
        tenants = catalog.Tenants,
        assignments = catalog.AccountRoleAssignments,
        relationships = catalog.AccountResourceRelationships,
        scenarios = scenarioRequests.Select(request => new
        {
            request,
            result = evaluator.Evaluate(request)
        }),
        showcase = new[]
        {
            new
            {
                title = "Keycloak Realm 匯入",
                detail = "客製 local-platform realm，包含 client、role、group、demo user、token claim 與登入 theme。",
                href = keycloak.Metadata
            },
            new
            {
                title = "RDBAC 授權評估",
                detail = "角色授權會同時檢查租戶、資源與監護關聯等條件。",
                href = "/api/access/evaluate"
            },
            new
            {
                title = "API 文件 (Scalar)",
                detail = "公開 Lab API 與管理端點的 OpenAPI 文件。",
                href = "/scalar/v1"
            },
            new
            {
                title = "客製管理台",
                detail = "可調整 in-memory 帳號、角色指派、帳號屬性與資源關聯。",
                href = "/admin/"
            }
        }
    };
}

static AdminAccountView CreateAdminAccountView(Account account, IamCatalog catalog, AuthorizationEvaluator evaluator) =>
    new(
        account,
        catalog.GetAttributes(account.Id),
        evaluator.GetAssignedRoles(account.Id),
        evaluator.GetEffectivePermissions(account.Id),
        catalog.AccountResourceRelationships
            .Where(relationship => string.Equals(relationship.AccountId, account.Id, StringComparison.OrdinalIgnoreCase))
            .ToArray());

static KeycloakMetadata CreateKeycloakMetadata(IConfiguration configuration)
{
    var realm = configuration["IamLab:Keycloak:Realm"] ?? "local-platform";
    var authority = configuration["IamLab:Keycloak:Authority"] ?? "http://keycloak:8080/realms/local-platform";
    var externalAuthority = configuration["IamLab:Keycloak:ExternalAuthority"] ?? "http://localhost:18080/realms/local-platform";

    return new KeycloakMetadata(
        realm,
        authority,
        externalAuthority,
        configuration["IamLab:Keycloak:PublicClientId"] ?? "local-platform-spa",
        configuration["IamLab:Keycloak:CliClientId"] ?? "iam-api-cli",
        $"{externalAuthority}/.well-known/openid-configuration",
        $"{externalAuthority}/protocol/openid-connect/token",
        $"{externalAuthority}/account");
}

public sealed record KeycloakMetadata(
    string Realm,
    string Authority,
    string ExternalAuthority,
    string PublicClientId,
    string CliClientId,
    string Metadata,
    string TokenEndpoint,
    string AccountConsole);

public partial class Program;
