# Local Platform IAM Lab

> 中文版: [README.md](README.md)

This is a public-safe IAM/RDBAC lab for GitHub. It starts Postgres, Keycloak, a custom `local-platform` realm, and an ASP.NET Core 10 IAM API with Docker Compose. It also includes a member and permission admin console plus Scalar/OpenAPI documentation.

## Goals

- Start a local IAM stack with one command: Postgres, Keycloak, and the .NET IAM API.
- Provide custom Keycloak content: realm, clients, roles, groups, demo users, token claims, and login theme.
- Model basic IAM relations: realm, client, tenant, account, role, and permission.
- Model RBAC relations: account -> role -> permission.
- Add RDBAC authorization with tenant, resource, and guardian relationship conditions.
- Provide a task-oriented admin console for searching members, editing demo account attributes, managing blacklist state, assigning or revoking roles, creating or removing resource relationships, and testing access decisions.
- Provide Scalar/OpenAPI for API exploration.
- Keep the repository public-safe: no real passwords, client secrets, tokens, private keys, webhook URLs, or real personal data.

In this lab, **RDBAC** means "Role + Domain/Resource Based Access Control": a role grant is valid only when the tenant or resource boundary is also satisfied.

## Quick Start

```bash
docker compose up --build
```

Services:

| Service | URL |
|---|---|
| Admin Console | `http://localhost:5080/admin/` |
| API Reference (Scalar) | `http://localhost:5080/scalar/v1` |
| .NET IAM API | `http://localhost:5080` |
| Keycloak Admin | `http://localhost:18080/admin` |
| Keycloak Realm Metadata | `http://localhost:18080/realms/local-platform/.well-known/openid-configuration` |
| Keycloak Account Console | `http://localhost:18080/realms/local-platform/account` |

Local demo admin:

```text
admin / local-dev-admin-password
```

All realm demo users use this public demo password:

```text
LocalDemo123!
```

| Username | Role intent |
|---|---|
| `internal-admin` | `platform-admin` |
| `ops-viewer` | `ops-viewer` |
| `academy-owner` | `tenant-admin` for `academy-north` |
| `teacher-amy` | `teacher` for `class-math-101` |
| `parent-lee` | `parent` / guardian of `student-001` |

## Admin Console Operations

The admin console is a usable member and permission workspace, not just a collection of raw API forms:

- Member directory: search by name, username, or email, and scan realm, role count, effective permission count, and blacklist state.
- Member profile: edit display name, email, enabled status, and demo attributes.
- Blacklist: disable a member and write `blacklist_status=blocked`, `blacklist_reason`, and `blacklist_at`; access evaluation denies disabled accounts.
- Roles and permissions: inspect assigned roles, role boundaries, and effective permissions, then assign or revoke roles.
- Resource relationships: create or remove `guardian`, `instructor`, `owner`, and similar resource relationships.
- Access testing: use preset scenarios or custom account, permission, tenant, and resource inputs to compare allow / deny decisions.
- Common tasks: the task rail jumps directly to member management, blacklist, permission setup, resource relationships, and access testing.

## Demo Flow

1. Open the admin console: `http://localhost:5080/admin/`
2. Search the member directory and select `teacher-amy`
3. Open Roles and Permissions to inspect the `teacher` role, the `class-math-101` boundary, and effective permissions
4. Open Access Testing and run the "teacher manages math class" and "teacher manages unassigned class" scenarios to compare allow / deny behavior
5. Open Blacklist, temporarily disable the member, confirm access is denied, then use Reset Demo Data to restore seed data
6. Open API Reference (Scalar): `http://localhost:5080/scalar/v1`
7. Open Keycloak Admin and inspect the `local-platform` realm

See [docs/lab-showcase.md](docs/lab-showcase.md) for a fuller walkthrough.

## Common API Checks

```bash
curl http://localhost:5080/healthz
curl http://localhost:5080/api/catalog
curl http://localhost:5080/api/integration/keycloak
curl http://localhost:5080/api/admin/overview
curl -H "X-Demo-Account: teacher-amy" "http://localhost:5080/api/me?tenantId=academy-north"
```

Get a Keycloak demo token:

```bash
curl -s -X POST "http://localhost:18080/realms/local-platform/protocol/openid-connect/token" \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "client_id=iam-api-cli" \
  -d "grant_type=password" \
  -d "username=teacher-amy" \
  -d "password=LocalDemo123!"
```

Access evaluation example:

```bash
curl -X POST http://localhost:5080/api/access/evaluate \
  -H "Content-Type: application/json" \
  -d '{
    "accountId": "teacher-amy",
    "permissionId": "learning.classes.manage",
    "tenantId": "academy-north",
    "resourceType": "class",
    "resourceId": "class-math-101"
  }'
```

## Main Endpoints

| Endpoint | Description |
|---|---|
| `GET /api/catalog` | IAM catalog summary |
| `GET /api/accounts` | Demo accounts |
| `GET /api/roles` | Roles |
| `GET /api/permissions` | Permissions |
| `GET /api/relationships/account-roles` | Account-role relations |
| `GET /api/relationships/role-permissions` | Role-permission relations |
| `GET /api/relationships/account-resources` | Account-resource relationships |
| `GET /api/integration/keycloak` | Keycloak integration metadata |
| `GET /api/admin/overview` | Lab state for the admin console |
| `PATCH /api/admin/accounts/{accountId}` | Edit demo account attributes and enabled status |
| `PUT /api/admin/role-assignments` | Create or update a demo role assignment |
| `POST /api/admin/role-assignments/delete` | Remove a demo role assignment |
| `PUT /api/admin/resource-relationships` | Create or update a demo resource relationship |
| `POST /api/admin/resource-relationships/delete` | Remove a demo resource relationship |
| `POST /api/access/evaluate` | Evaluate access for a supplied account |
| `POST /api/access/check-current` | Evaluate access for the current `X-Demo-Account` identity |
| `GET /api/me` | Current demo identity, assigned roles, and effective permissions |

## RDBAC Examples

- `platform-admin`: platform-wide access with `None`.
- `tenant-admin`: tenant-scoped access with `SameTenant`.
- `teacher`: assigned class access with `AssignedResource`.
- `parent`: guardian-only student access with `GuardianOfStudent`.

The admin console edits the .NET API in-memory lab state. Restarting the API container or using Reset Demo Data returns it to seed data. Keycloak realm data can be inspected separately in the Keycloak Admin Console.

Blacklist is a demo admin feature: the console disables the account and stores the reason in attributes. The authorization evaluator denies disabled accounts. A production system would usually store blacklist state, audit records, and operator identity in dedicated tables or audit logs.

## Documentation

- RDBAC model: [docs/rdbac-model.md](docs/rdbac-model.md)
- Keycloak setup: [docs/keycloak.md](docs/keycloak.md)
- Demo flow: [docs/lab-showcase.md](docs/lab-showcase.md)
- RDBMS schema reference: [docs/schema.sql](docs/schema.sql)

## Run Only The .NET API

```bash
dotnet restore
dotnet run --project src/LocalPlatform.IamLab.Api --urls http://localhost:5080
```

## Validation

```bash
scripts/smoke-test.sh
```

The smoke test checks the API, OpenAPI document, admin console, Keycloak token flow, and RDBAC allow/deny cases.

## Public Safety Rules

- `.env` and `.env.*` are ignored; only `.env.example` should be committed.
- Compose passwords are local demo values, explicitly public, and must not be used in production.
- Demo emails use `example.com`.
- Do not commit real passwords, client secrets, tokens, private keys, certificates, or webhook URLs.
- Use environment variables, a secret manager, or platform-managed secret storage for real deployments.
