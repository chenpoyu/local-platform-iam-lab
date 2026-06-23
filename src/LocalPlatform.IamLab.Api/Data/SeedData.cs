using LocalPlatform.IamLab.Api.Domain;

namespace LocalPlatform.IamLab.Api.Data;

public static class SeedData
{
    public static IamCatalog Create()
    {
        var realms = new[]
        {
            new Realm("internal", "Internal Operations", "Employees, operators, and platform administrators.", false),
            new Realm("business", "Business Applications", "Tenant users such as academy owners, teachers, and parents.", true),
            new Realm("external", "External Integrations", "Public portals and machine-to-machine integrations.", false)
        };

        var clients = new[]
        {
            new ClientApplication("ops-console", "internal", "Operations Console", true, new[] { "http://localhost:9020/*" }),
            new ClientApplication("audit-dashboard", "internal", "Audit Dashboard", true, new[] { "http://localhost:9021/*" }),
            new ClientApplication("learning-hub", "business", "Learning Hub", true, new[] { "http://localhost:9010/*" }),
            new ClientApplication("family-portal", "business", "Family Portal", true, new[] { "http://localhost:9011/*" }),
            new ClientApplication("issue-portal", "external", "Issue Portal", true, new[] { "http://localhost:19080/*" }),
            new ClientApplication("automation-worker", "external", "Automation Worker", false, Array.Empty<string>())
        };

        var tenants = new[]
        {
            new Tenant("platform", "Platform", "global"),
            new Tenant("academy-north", "North Academy", "taipei"),
            new Tenant("academy-south", "South Academy", "kaohsiung")
        };

        var accounts = new[]
        {
            new Account("acc-internal-admin", "internal-admin", "Internal Admin", "internal-admin@example.com", "internal", AccountType.Human, true),
            new Account("acc-ops-viewer", "ops-viewer", "Ops Viewer", "ops-viewer@example.com", "internal", AccountType.Human, true),
            new Account("acc-academy-owner", "academy-owner", "Academy Owner", "academy-owner@example.com", "business", AccountType.Human, true),
            new Account("acc-teacher-amy", "teacher-amy", "Teacher Amy", "teacher-amy@example.com", "business", AccountType.Human, true),
            new Account("acc-parent-lee", "parent-lee", "Parent Lee", "parent-lee@example.com", "business", AccountType.Human, true),
            new Account("svc-automation-worker", "automation-worker", "Automation Worker", "automation-worker@example.com", "external", AccountType.Service, true)
        };

        var roles = new[]
        {
            new Role("platform-admin", "Platform Admin", "Full platform administration across realms and tenants.", RoleScope.Platform),
            new Role("ops-viewer", "Ops Viewer", "Read-only operational and audit visibility.", RoleScope.Platform),
            new Role("tenant-admin", "Tenant Admin", "Manage accounts and assignments inside one tenant.", RoleScope.Tenant),
            new Role("teacher", "Teacher", "Manage assigned classes and class-scoped student records.", RoleScope.Resource),
            new Role("parent", "Parent", "Read student records through guardian relationships.", RoleScope.Resource),
            new Role("service-client", "Service Client", "Run approved machine-to-machine integration tasks.", RoleScope.Service)
        };

        var permissions = new[]
        {
            new Permission("identity.accounts.read", "identity.accounts", "read", "Read account profiles and status."),
            new Permission("identity.accounts.manage", "identity.accounts", "manage", "Create, update, disable, or invite accounts."),
            new Permission("identity.roles.read", "identity.roles", "read", "Read roles and role assignments."),
            new Permission("identity.roles.assign", "identity.roles", "assign", "Assign roles to accounts."),
            new Permission("identity.permissions.read", "identity.permissions", "read", "Read permission catalog entries."),
            new Permission("tenant.profile.read", "tenant.profile", "read", "Read tenant metadata."),
            new Permission("learning.classes.read", "learning.classes", "read", "Read class information."),
            new Permission("learning.classes.manage", "learning.classes", "manage", "Create or update class information."),
            new Permission("learning.students.read", "learning.students", "read", "Read student records."),
            new Permission("learning.attendance.write", "learning.attendance", "write", "Write attendance records."),
            new Permission("audit.events.read", "audit.events", "read", "Read security and access audit events."),
            new Permission("integration.webhooks.publish", "integration.webhooks", "publish", "Publish approved integration webhook events.")
        };

        var accountRoleAssignments = new[]
        {
            new AccountRoleAssignment("acc-internal-admin", "platform-admin", null, null, null, "seed:internal-admin"),
            new AccountRoleAssignment("acc-ops-viewer", "ops-viewer", null, null, null, "seed:ops-viewer"),
            new AccountRoleAssignment("acc-academy-owner", "tenant-admin", "academy-north", null, null, "seed:academy-owner"),
            new AccountRoleAssignment("acc-teacher-amy", "teacher", "academy-north", "class", "class-math-101", "seed:class-assignment"),
            new AccountRoleAssignment("acc-parent-lee", "parent", "academy-north", "student", "student-001", "seed:guardian"),
            new AccountRoleAssignment("svc-automation-worker", "service-client", null, null, null, "seed:service-client")
        };

        var rolePermissionGrants = new List<RolePermissionGrant>();
        rolePermissionGrants.AddRange(permissions.Select(permission =>
            new RolePermissionGrant("platform-admin", permission.Id, GrantCondition.None, "Platform admin bypass for demo lab.")));

        rolePermissionGrants.AddRange(new[]
        {
            new RolePermissionGrant("ops-viewer", "identity.accounts.read", GrantCondition.None, "Operations read-only identity visibility."),
            new RolePermissionGrant("ops-viewer", "identity.roles.read", GrantCondition.None, "Operations read-only role visibility."),
            new RolePermissionGrant("ops-viewer", "identity.permissions.read", GrantCondition.None, "Operations read-only permission visibility."),
            new RolePermissionGrant("ops-viewer", "audit.events.read", GrantCondition.None, "Operations read-only audit visibility."),
            new RolePermissionGrant("tenant-admin", "tenant.profile.read", GrantCondition.SameTenant, "Tenant admin can read assigned tenant profile."),
            new RolePermissionGrant("tenant-admin", "identity.accounts.read", GrantCondition.SameTenant, "Tenant admin can read accounts in assigned tenant."),
            new RolePermissionGrant("tenant-admin", "identity.accounts.manage", GrantCondition.SameTenant, "Tenant admin can manage accounts in assigned tenant."),
            new RolePermissionGrant("tenant-admin", "identity.roles.read", GrantCondition.SameTenant, "Tenant admin can read roles in assigned tenant."),
            new RolePermissionGrant("tenant-admin", "identity.roles.assign", GrantCondition.SameTenant, "Tenant admin can assign roles in assigned tenant."),
            new RolePermissionGrant("tenant-admin", "identity.permissions.read", GrantCondition.SameTenant, "Tenant admin can inspect permission catalog in assigned tenant."),
            new RolePermissionGrant("teacher", "learning.classes.read", GrantCondition.AssignedResource, "Teacher can read assigned classes."),
            new RolePermissionGrant("teacher", "learning.classes.manage", GrantCondition.AssignedResource, "Teacher can manage assigned classes."),
            new RolePermissionGrant("teacher", "learning.students.read", GrantCondition.AssignedResource, "Teacher can read rosters through assigned class scope."),
            new RolePermissionGrant("teacher", "learning.attendance.write", GrantCondition.AssignedResource, "Teacher can write attendance for assigned class scope."),
            new RolePermissionGrant("parent", "learning.students.read", GrantCondition.GuardianOfStudent, "Parent can read student records through guardian relationship."),
            new RolePermissionGrant("service-client", "integration.webhooks.publish", GrantCondition.None, "Service client can publish approved integration webhooks.")
        });

        var accountResourceRelationships = new[]
        {
            new AccountResourceRelationship("acc-teacher-amy", "instructor", "academy-north", "class", "class-math-101"),
            new AccountResourceRelationship("acc-parent-lee", "guardian", "academy-north", "student", "student-001")
        };

        var accountAttributes = new[]
        {
            new AccountAttributeSet("acc-internal-admin", new Dictionary<string, string>
            {
                ["lab_account_id"] = "acc-internal-admin",
                ["locale"] = "zh-TW"
            }),
            new AccountAttributeSet("acc-ops-viewer", new Dictionary<string, string>
            {
                ["lab_account_id"] = "acc-ops-viewer",
                ["locale"] = "en"
            }),
            new AccountAttributeSet("acc-academy-owner", new Dictionary<string, string>
            {
                ["lab_account_id"] = "acc-academy-owner",
                ["tenant_id"] = "academy-north",
                ["locale"] = "zh-TW"
            }),
            new AccountAttributeSet("acc-teacher-amy", new Dictionary<string, string>
            {
                ["lab_account_id"] = "acc-teacher-amy",
                ["tenant_id"] = "academy-north",
                ["resource_scope"] = "class:class-math-101",
                ["locale"] = "zh-TW"
            }),
            new AccountAttributeSet("acc-parent-lee", new Dictionary<string, string>
            {
                ["lab_account_id"] = "acc-parent-lee",
                ["tenant_id"] = "academy-north",
                ["resource_scope"] = "student:student-001",
                ["relationship"] = "guardian:student-001",
                ["locale"] = "zh-TW"
            }),
            new AccountAttributeSet("svc-automation-worker", new Dictionary<string, string>
            {
                ["lab_account_id"] = "svc-automation-worker",
                ["client_type"] = "service",
                ["locale"] = "en"
            })
        };

        return new IamCatalog(
            realms,
            clients,
            tenants,
            accounts,
            roles,
            permissions,
            accountRoleAssignments,
            rolePermissionGrants,
            accountResourceRelationships,
            accountAttributes);
    }
}
