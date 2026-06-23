using LocalPlatform.IamLab.Api.Domain;

namespace LocalPlatform.IamLab.Api.Services;

public sealed class AuthorizationEvaluator
{
    private readonly IamCatalog _catalog;

    public AuthorizationEvaluator(IamCatalog catalog)
    {
        _catalog = catalog;
    }

    public AccessEvaluationResult Evaluate(AccessEvaluationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.AccountId))
        {
            return Deny(request.AccountId, request.PermissionId, "AccountId is required.");
        }

        var account = _catalog.FindAccount(request.AccountId);
        if (account is null)
        {
            return Deny(request.AccountId, request.PermissionId, "Account was not found.");
        }

        if (!account.Enabled)
        {
            return Deny(account.Id, request.PermissionId, "Account is disabled.");
        }

        var permission = ResolvePermission(request);
        if (permission is null)
        {
            return Deny(account.Id, request.PermissionId, "Permission was not found. Use permissionId or resource/action.");
        }

        var reasons = new List<string>();
        var assignments = _catalog.AccountRoleAssignments
            .Where(assignment => Matches(assignment.AccountId, account.Id))
            .ToArray();

        if (assignments.Length == 0)
        {
            return Deny(account.Id, permission.Id, "Account has no role assignments.");
        }

        foreach (var assignment in assignments)
        {
            var role = _catalog.FindRole(assignment.RoleId);
            if (role is null)
            {
                reasons.Add($"Role '{assignment.RoleId}' was not found.");
                continue;
            }

            var grants = _catalog.RolePermissionGrants
                .Where(grant => Matches(grant.RoleId, role.Id) && Matches(grant.PermissionId, permission.Id))
                .ToArray();

            if (grants.Length == 0)
            {
                reasons.Add($"Role '{role.Id}' does not grant '{permission.Id}'.");
                continue;
            }

            foreach (var grant in grants)
            {
                if (!IsConditionSatisfied(grant.Condition, assignment, request))
                {
                    reasons.Add($"Role '{role.Id}' grant '{permission.Id}' failed condition '{grant.Condition}'.");
                    continue;
                }

                return new AccessEvaluationResult(
                    true,
                    account.Id,
                    permission.Id,
                    "allow",
                    new[] { $"Matched role '{role.Id}' with condition '{grant.Condition}'." },
                    new MatchedAccessGrant(
                        role.Id,
                        role.DisplayName,
                        permission.Id,
                        grant.Condition,
                        assignment.TenantId,
                        assignment.ResourceType,
                        assignment.ResourceId));
            }
        }

        return new AccessEvaluationResult(
            false,
            account.Id,
            permission.Id,
            "deny",
            reasons.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            null);
    }

    public IReadOnlyList<AssignedRoleView> GetAssignedRoles(string accountId, string? tenantId = null)
    {
        var account = _catalog.FindAccount(accountId);
        if (account is null)
        {
            return Array.Empty<AssignedRoleView>();
        }

        return _catalog.AccountRoleAssignments
            .Where(assignment => Matches(assignment.AccountId, account.Id))
            .Where(assignment => TenantFilterMatches(assignment.TenantId, tenantId))
            .Select(assignment => (Assignment: assignment, Role: _catalog.FindRole(assignment.RoleId)))
            .Where(row => row.Role is not null)
            .Select(row => new AssignedRoleView(
                row.Role!.Id,
                row.Role.DisplayName,
                row.Role.Scope,
                row.Assignment.TenantId,
                row.Assignment.ResourceType,
                row.Assignment.ResourceId,
                row.Assignment.Source))
            .ToArray();
    }

    public IReadOnlyList<EffectivePermissionView> GetEffectivePermissions(string accountId, string? tenantId = null)
    {
        var account = _catalog.FindAccount(accountId);
        if (account is null)
        {
            return Array.Empty<EffectivePermissionView>();
        }

        var query =
            from assignment in _catalog.AccountRoleAssignments
            where Matches(assignment.AccountId, account.Id)
            where TenantFilterMatches(assignment.TenantId, tenantId)
            join role in _catalog.Roles on assignment.RoleId equals role.Id
            join grant in _catalog.RolePermissionGrants on role.Id equals grant.RoleId
            join permission in _catalog.Permissions on grant.PermissionId equals permission.Id
            select new EffectivePermissionView(
                permission.Id,
                permission.Resource,
                permission.Action,
                role.Id,
                role.DisplayName,
                grant.Condition,
                assignment.TenantId,
                assignment.ResourceType,
                assignment.ResourceId);

        return query
            .Distinct()
            .OrderBy(permission => permission.PermissionId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(permission => permission.RoleId, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private Permission? ResolvePermission(AccessEvaluationRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.PermissionId))
        {
            return _catalog.FindPermission(request.PermissionId);
        }

        return string.IsNullOrWhiteSpace(request.Resource) || string.IsNullOrWhiteSpace(request.Action)
            ? null
            : _catalog.FindPermission(request.Resource, request.Action);
    }

    private bool IsConditionSatisfied(
        GrantCondition condition,
        AccountRoleAssignment assignment,
        AccessEvaluationRequest request) =>
        condition switch
        {
            GrantCondition.None => true,
            GrantCondition.SameTenant => IsSameTenant(assignment, request),
            GrantCondition.AssignedResource => IsAssignedResource(assignment, request),
            GrantCondition.GuardianOfStudent => HasGuardianRelationship(assignment.AccountId, request),
            _ => false
        };

    private static bool IsSameTenant(AccountRoleAssignment assignment, AccessEvaluationRequest request)
    {
        if (string.IsNullOrWhiteSpace(assignment.TenantId))
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(request.TenantId) && Matches(assignment.TenantId, request.TenantId);
    }

    private static bool IsAssignedResource(AccountRoleAssignment assignment, AccessEvaluationRequest request)
    {
        if (!IsSameTenant(assignment, request))
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(assignment.ResourceType)
            && !string.IsNullOrWhiteSpace(assignment.ResourceId)
            && !string.IsNullOrWhiteSpace(request.ResourceType)
            && !string.IsNullOrWhiteSpace(request.ResourceId)
            && Matches(assignment.ResourceType, request.ResourceType)
            && Matches(assignment.ResourceId, request.ResourceId);
    }

    private bool HasGuardianRelationship(string accountId, AccessEvaluationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.TenantId)
            || string.IsNullOrWhiteSpace(request.ResourceType)
            || string.IsNullOrWhiteSpace(request.ResourceId))
        {
            return false;
        }

        return _catalog.AccountResourceRelationships.Any(relationship =>
            Matches(relationship.AccountId, accountId)
            && Matches(relationship.Relation, "guardian")
            && Matches(relationship.TenantId, request.TenantId)
            && Matches(relationship.ResourceType, request.ResourceType)
            && Matches(relationship.ResourceId, request.ResourceId));
    }

    private static bool TenantFilterMatches(string? assignmentTenantId, string? requestedTenantId) =>
        string.IsNullOrWhiteSpace(requestedTenantId)
        || string.IsNullOrWhiteSpace(assignmentTenantId)
        || Matches(assignmentTenantId, requestedTenantId);

    private static AccessEvaluationResult Deny(string accountId, string? permissionId, string reason) =>
        new(false, accountId, permissionId, "deny", new[] { reason }, null);

    private static bool Matches(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
