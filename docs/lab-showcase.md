# Lab Showcase

Use this flow to present the lab quickly.

這份流程用來快速展示本機 IAM/RDBAC lab，重點是「會員怎麼管理、權限怎麼設定、授權結果怎麼驗證」。

## 1. Start the Stack

```bash
docker compose up --build
```

Open:

- Custom Admin Console: `http://localhost:5080/admin/`
- API Reference (Scalar): `http://localhost:5080/scalar/v1`
- Keycloak Admin: `http://localhost:18080/admin`

## 2. Show Keycloak IAM Content

In Keycloak Admin, open the `local-platform` realm.

Show:

- Realm roles: `platform-admin`, `ops-viewer`, `tenant-admin`, `teacher`, `parent`, `service-client`
- Clients: `local-platform-spa`, `ops-console`, `iam-api-cli`
- Groups under `/tenants/academy-north`
- Demo user attributes such as `tenant_id`, `resource_scope`, and `relationship`
- Custom login theme under `config/keycloak/themes/local-platform`

## 3. Show The Custom Admin Console

Open `http://localhost:5080/admin/`.

The admin console is organized around the operations a platform operator would expect:

- Member directory: search and select a member.
- Member profile: edit profile fields and attributes.
- Blacklist: disable or re-enable the selected member.
- Roles and permissions: assign or revoke roles, then inspect effective permissions.
- Resource relationships: add or remove guardian / instructor style relationships.
- Access testing: run preset or custom allow / deny checks.
- Common tasks: jump directly to the operation above.

Useful demo script:

1. Search for `teacher-amy` in the member directory.
2. Open **Roles and Permissions**.
3. Show that `teacher-amy` has the `teacher` role scoped to `academy-north / class:class-math-101`.
4. Show effective permissions such as `learning.classes.manage` and `learning.attendance.write`.
5. Open **Access Testing**.
6. Run the preset for the assigned class and point out the allow decision.
7. Run the preset for an unassigned class and point out the deny decision.
8. Open **Blacklist**, block the member, and explain that disabled accounts are denied before grants are evaluated.
9. Use **Reset Demo Data** to restore the seed state.

The admin page edits the .NET API in-memory lab state. It is intended for demonstrating RDBAC behavior without storing secrets or requiring a production database. The blacklist flow is also demo-only: it disables the account and stores the reason in account attributes.

## 4. Show API Reference (Scalar)

Open `http://localhost:5080/scalar/v1`.

Highlight:

- `POST /api/access/evaluate`
- `GET /api/admin/overview`
- `PATCH /api/admin/accounts/{accountId}`
- `PUT /api/admin/role-assignments`
- `POST /api/admin/role-assignments/delete`
- `PUT /api/admin/resource-relationships`
- `POST /api/admin/resource-relationships/delete`

## 5. Show RDBAC Behavior

Allow case:

```bash
curl -s -X POST http://localhost:5080/api/access/evaluate \
  -H "Content-Type: application/json" \
  -d '{
    "accountId": "teacher-amy",
    "permissionId": "learning.classes.manage",
    "tenantId": "academy-north",
    "resourceType": "class",
    "resourceId": "class-math-101"
  }'
```

Deny case:

```bash
curl -s -X POST http://localhost:5080/api/access/evaluate \
  -H "Content-Type: application/json" \
  -d '{
    "accountId": "teacher-amy",
    "permissionId": "learning.classes.manage",
    "tenantId": "academy-north",
    "resourceType": "class",
    "resourceId": "class-science-201"
  }'
```

Disabled account / blacklist case:

```bash
curl -s -X PATCH http://localhost:5080/api/admin/accounts/acc-teacher-amy \
  -H "Content-Type: application/json" \
  -d '{
    "enabled": false,
    "attributes": {
      "lab_account_id": "acc-teacher-amy",
      "tenant_id": "academy-north",
      "resource_scope": "class:class-math-101",
      "blacklist_status": "blocked",
      "blacklist_reason": "demo-block"
    }
  }'
```

Then run the allow-case request again. The response should deny access because the account is disabled.

Restore seed data after this check:

```bash
curl -s -X POST http://localhost:5080/api/admin/reset \
  -H "Content-Type: application/json" \
  -d '{}'
```

## 6. Validate

```bash
scripts/smoke-test.sh
```
