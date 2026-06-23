# RDBAC Model

This lab uses **RDBAC** as a practical extension of RBAC: role grants are evaluated with domain and resource boundaries.

本 lab 將 **RDBAC** 定義為 RBAC 的實務延伸：角色授權不只看「帳號是否有角色」，也會檢查 tenant、resource、relationship 等邊界。

## Core relations

```text
realm
  └─ client_application

account
  └─ account_role_assignment ── role
                                  └─ role_permission_grant ── permission

account
  └─ account_resource_relationship ── resource reference

account
  └─ account_attribute_set ── demo metadata / blacklist flags
```

## Evaluation flow

Authorization evaluation runs in this order:

1. Resolve the account by ID or username.
2. Deny immediately when the account is disabled. The admin console uses this behavior for the demo blacklist flow.
3. Resolve the requested permission by `permissionId` or by `resource` + `action`.
4. Load the account's assigned roles.
5. For each matching role grant, evaluate the grant condition against the request tenant, resource, or relationship.
6. Allow only when one role grant matches the permission and its condition is satisfied.

授權流程會先檢查帳號狀態，再檢查角色與條件。因此管理台的黑名單功能會把帳號停用，讓 evaluator 在進入角色授權前就拒絕。

## Evaluation conditions

| Condition | Meaning | Example |
|---|---|---|
| `None` | Role grant is enough. | Platform admin can read audit events. |
| `SameTenant` | Request tenant must match the assignment tenant. | Tenant admin manages accounts in `academy-north`. |
| `AssignedResource` | Request resource must match assignment resource. | Teacher manages `class-math-101`. |
| `GuardianOfStudent` | Account must have a guardian relationship to the requested student. | Parent reads `student-001`. |

## Admin console operations

The admin console manipulates the in-memory catalog used by the .NET API:

| Operation | Data changed | Effect |
|---|---|---|
| Edit member profile | `Account` and account attributes | Updates display name, email, enabled state, and demo metadata. |
| Add to blacklist | `Account.Enabled=false` and attributes such as `blacklist_status` | Access evaluation denies the account before role grants are checked. |
| Assign role | `AccountRoleAssignment` | Adds or replaces the selected role assignment for an account. |
| Revoke role | `AccountRoleAssignment` | Removes that role assignment from the account. |
| Add resource relationship | `AccountResourceRelationship` | Makes relationship-based grants such as `GuardianOfStudent` pass. |
| Remove resource relationship | `AccountResourceRelationship` | Makes relationship-based grants fail when the relationship is required. |

## Public safety

All records are demo-only:

- Emails use `example.com`.
- No passwords, client secrets, tokens, private keys, or webhook URLs are stored.
- Blacklist state is demo metadata in account attributes; production systems should store operator, timestamp, reason, and audit details in durable records.
- Real IAM deployments should move secrets to environment variables, a vault, or platform-managed secret storage.
