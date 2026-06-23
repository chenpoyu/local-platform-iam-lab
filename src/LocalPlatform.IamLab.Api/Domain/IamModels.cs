namespace LocalPlatform.IamLab.Api.Domain;

public sealed record Realm(
    string Id,
    string DisplayName,
    string Purpose,
    bool UserRegistrationEnabled);

public sealed record ClientApplication(
    string Id,
    string RealmId,
    string DisplayName,
    bool PublicClient,
    IReadOnlyList<string> RedirectUris);

public sealed record Tenant(
    string Id,
    string DisplayName,
    string Region);

public sealed record Account(
    string Id,
    string Username,
    string DisplayName,
    string Email,
    string RealmId,
    AccountType Type,
    bool Enabled);

public sealed record AccountAttributeSet(
    string AccountId,
    IReadOnlyDictionary<string, string> Values);

public enum AccountType
{
    Human,
    Service
}

public sealed record Role(
    string Id,
    string DisplayName,
    string Description,
    RoleScope Scope);

public enum RoleScope
{
    Platform,
    Tenant,
    Resource,
    Service
}

public sealed record Permission(
    string Id,
    string Resource,
    string Action,
    string Description);

public sealed record AccountRoleAssignment(
    string AccountId,
    string RoleId,
    string? TenantId,
    string? ResourceType,
    string? ResourceId,
    string Source);

public sealed record RolePermissionGrant(
    string RoleId,
    string PermissionId,
    GrantCondition Condition,
    string Description);

public enum GrantCondition
{
    None,
    SameTenant,
    AssignedResource,
    GuardianOfStudent
}

public sealed record AccountResourceRelationship(
    string AccountId,
    string Relation,
    string TenantId,
    string ResourceType,
    string ResourceId);

public sealed record AccessEvaluationRequest(
    string AccountId,
    string? PermissionId = null,
    string? Resource = null,
    string? Action = null,
    string? TenantId = null,
    string? ResourceType = null,
    string? ResourceId = null);

public sealed record AccessCheckRequest(
    string? PermissionId = null,
    string? Resource = null,
    string? Action = null,
    string? TenantId = null,
    string? ResourceType = null,
    string? ResourceId = null);

public sealed record AccessEvaluationResult(
    bool Allowed,
    string AccountId,
    string? PermissionId,
    string Decision,
    IReadOnlyList<string> Reasons,
    MatchedAccessGrant? MatchedGrant);

public sealed record MatchedAccessGrant(
    string RoleId,
    string RoleName,
    string PermissionId,
    GrantCondition Condition,
    string? TenantId,
    string? ResourceType,
    string? ResourceId);

public sealed record AssignedRoleView(
    string RoleId,
    string RoleName,
    RoleScope Scope,
    string? TenantId,
    string? ResourceType,
    string? ResourceId,
    string Source);

public sealed record EffectivePermissionView(
    string PermissionId,
    string Resource,
    string Action,
    string RoleId,
    string RoleName,
    GrantCondition Condition,
    string? TenantId,
    string? ResourceType,
    string? ResourceId);

public sealed record UpdateAccountRequest(
    string? DisplayName = null,
    string? Email = null,
    bool? Enabled = null,
    IReadOnlyDictionary<string, string>? Attributes = null);

public sealed record UpsertRoleAssignmentRequest(
    string AccountId,
    string RoleId,
    string? TenantId = null,
    string? ResourceType = null,
    string? ResourceId = null,
    string? Source = null);

public sealed record DeleteRoleAssignmentRequest(
    string AccountId,
    string RoleId);

public sealed record UpsertResourceRelationshipRequest(
    string AccountId,
    string Relation,
    string TenantId,
    string ResourceType,
    string ResourceId);

public sealed record DeleteResourceRelationshipRequest(
    string AccountId,
    string Relation,
    string TenantId,
    string ResourceType,
    string ResourceId);

public sealed record AdminAccountView(
    Account Account,
    IReadOnlyDictionary<string, string> Attributes,
    IReadOnlyList<AssignedRoleView> Roles,
    IReadOnlyList<EffectivePermissionView> EffectivePermissions,
    IReadOnlyList<AccountResourceRelationship> Relationships);

public sealed class IamCatalog
{
    private readonly object _sync = new();
    private readonly List<Realm> _realms;
    private readonly List<ClientApplication> _clients;
    private readonly List<Tenant> _tenants;
    private readonly List<Account> _accounts;
    private readonly List<Role> _roles;
    private readonly List<Permission> _permissions;
    private readonly List<AccountRoleAssignment> _accountRoleAssignments;
    private readonly List<RolePermissionGrant> _rolePermissionGrants;
    private readonly List<AccountResourceRelationship> _accountResourceRelationships;
    private readonly List<AccountAttributeSet> _accountAttributes;

    public IamCatalog(
        IReadOnlyList<Realm> realms,
        IReadOnlyList<ClientApplication> clients,
        IReadOnlyList<Tenant> tenants,
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Role> roles,
        IReadOnlyList<Permission> permissions,
        IReadOnlyList<AccountRoleAssignment> accountRoleAssignments,
        IReadOnlyList<RolePermissionGrant> rolePermissionGrants,
        IReadOnlyList<AccountResourceRelationship> accountResourceRelationships,
        IReadOnlyList<AccountAttributeSet>? accountAttributes = null)
    {
        _realms = realms.ToList();
        _clients = clients.ToList();
        _tenants = tenants.ToList();
        _accounts = accounts.ToList();
        _roles = roles.ToList();
        _permissions = permissions.ToList();
        _accountRoleAssignments = accountRoleAssignments.ToList();
        _rolePermissionGrants = rolePermissionGrants.ToList();
        _accountResourceRelationships = accountResourceRelationships.ToList();
        _accountAttributes = accountAttributes?.ToList() ?? new List<AccountAttributeSet>();
    }

    public IReadOnlyList<Realm> Realms => _realms;
    public IReadOnlyList<ClientApplication> Clients => _clients;
    public IReadOnlyList<Tenant> Tenants => _tenants;
    public IReadOnlyList<Account> Accounts => _accounts;
    public IReadOnlyList<Role> Roles => _roles;
    public IReadOnlyList<Permission> Permissions => _permissions;
    public IReadOnlyList<AccountRoleAssignment> AccountRoleAssignments => _accountRoleAssignments;
    public IReadOnlyList<RolePermissionGrant> RolePermissionGrants => _rolePermissionGrants;
    public IReadOnlyList<AccountResourceRelationship> AccountResourceRelationships => _accountResourceRelationships;
    public IReadOnlyList<AccountAttributeSet> AccountAttributes => _accountAttributes;

    public Account? FindAccount(string idOrUsername) =>
        _accounts.FirstOrDefault(account =>
            Matches(account.Id, idOrUsername) || Matches(account.Username, idOrUsername));

    public Role? FindRole(string roleId) =>
        _roles.FirstOrDefault(role => Matches(role.Id, roleId));

    public Permission? FindPermission(string permissionId) =>
        _permissions.FirstOrDefault(permission => Matches(permission.Id, permissionId));

    public Permission? FindPermission(string resource, string action) =>
        _permissions.FirstOrDefault(permission =>
            Matches(permission.Resource, resource) && Matches(permission.Action, action));

    public IReadOnlyDictionary<string, string> GetAttributes(string accountId) =>
        _accountAttributes.FirstOrDefault(attributes => Matches(attributes.AccountId, accountId))?.Values
        ?? new Dictionary<string, string>();

    public Account? UpdateAccount(string idOrUsername, UpdateAccountRequest request)
    {
        lock (_sync)
        {
            var index = _accounts.FindIndex(account =>
                Matches(account.Id, idOrUsername) || Matches(account.Username, idOrUsername));

            if (index < 0)
            {
                return null;
            }

            var current = _accounts[index];
            var updated = current with
            {
                DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? current.DisplayName : request.DisplayName.Trim(),
                Email = string.IsNullOrWhiteSpace(request.Email) ? current.Email : request.Email.Trim(),
                Enabled = request.Enabled ?? current.Enabled
            };

            _accounts[index] = updated;

            if (request.Attributes is not null)
            {
                UpsertAttributesCore(updated.Id, request.Attributes);
            }

            return updated;
        }
    }

    public AccountAttributeSet UpsertAttributes(string accountId, IReadOnlyDictionary<string, string> values)
    {
        lock (_sync)
        {
            return UpsertAttributesCore(accountId, values);
        }
    }

    public AccountRoleAssignment? UpsertRoleAssignment(UpsertRoleAssignmentRequest request)
    {
        lock (_sync)
        {
            var account = FindAccount(request.AccountId);
            var role = FindRole(request.RoleId);
            if (account is null || role is null)
            {
                return null;
            }

            _accountRoleAssignments.RemoveAll(assignment =>
                Matches(assignment.AccountId, account.Id) && Matches(assignment.RoleId, role.Id));

            var assignment = new AccountRoleAssignment(
                account.Id,
                role.Id,
                Normalize(request.TenantId),
                Normalize(request.ResourceType),
                Normalize(request.ResourceId),
                string.IsNullOrWhiteSpace(request.Source) ? "admin-ui" : request.Source.Trim());

            _accountRoleAssignments.Add(assignment);
            return assignment;
        }
    }

    public bool DeleteRoleAssignment(DeleteRoleAssignmentRequest request)
    {
        lock (_sync)
        {
            var account = FindAccount(request.AccountId);
            if (account is null)
            {
                return false;
            }

            return _accountRoleAssignments.RemoveAll(assignment =>
                Matches(assignment.AccountId, account.Id) && Matches(assignment.RoleId, request.RoleId)) > 0;
        }
    }

    public AccountResourceRelationship? UpsertResourceRelationship(UpsertResourceRelationshipRequest request)
    {
        lock (_sync)
        {
            var account = FindAccount(request.AccountId);
            if (account is null)
            {
                return null;
            }

            _accountResourceRelationships.RemoveAll(relationship =>
                Matches(relationship.AccountId, account.Id)
                && Matches(relationship.Relation, request.Relation)
                && Matches(relationship.ResourceType, request.ResourceType));

            var relationship = new AccountResourceRelationship(
                account.Id,
                request.Relation.Trim(),
                request.TenantId.Trim(),
                request.ResourceType.Trim(),
                request.ResourceId.Trim());

            _accountResourceRelationships.Add(relationship);
            return relationship;
        }
    }

    public bool DeleteResourceRelationship(DeleteResourceRelationshipRequest request)
    {
        lock (_sync)
        {
            var account = FindAccount(request.AccountId);
            if (account is null)
            {
                return false;
            }

            return _accountResourceRelationships.RemoveAll(relationship =>
                Matches(relationship.AccountId, account.Id)
                && Matches(relationship.Relation, request.Relation)
                && Matches(relationship.TenantId, request.TenantId)
                && Matches(relationship.ResourceType, request.ResourceType)
                && Matches(relationship.ResourceId, request.ResourceId)) > 0;
        }
    }

    public void ReplaceWith(IamCatalog source)
    {
        lock (_sync)
        {
            Replace(_realms, source.Realms);
            Replace(_clients, source.Clients);
            Replace(_tenants, source.Tenants);
            Replace(_accounts, source.Accounts);
            Replace(_roles, source.Roles);
            Replace(_permissions, source.Permissions);
            Replace(_accountRoleAssignments, source.AccountRoleAssignments);
            Replace(_rolePermissionGrants, source.RolePermissionGrants);
            Replace(_accountResourceRelationships, source.AccountResourceRelationships);
            Replace(_accountAttributes, source.AccountAttributes);
        }
    }

    private AccountAttributeSet UpsertAttributesCore(string accountId, IReadOnlyDictionary<string, string> values)
    {
        var normalized = values
            .Where(pair => !string.IsNullOrWhiteSpace(pair.Key))
            .ToDictionary(
                pair => pair.Key.Trim(),
                pair => pair.Value?.Trim() ?? string.Empty,
                StringComparer.OrdinalIgnoreCase);

        var index = _accountAttributes.FindIndex(attributes => Matches(attributes.AccountId, accountId));
        var updated = new AccountAttributeSet(accountId, normalized);

        if (index < 0)
        {
            _accountAttributes.Add(updated);
        }
        else
        {
            _accountAttributes[index] = updated;
        }

        return updated;
    }

    private static void Replace<T>(List<T> target, IReadOnlyList<T> source)
    {
        target.Clear();
        target.AddRange(source);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool Matches(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
