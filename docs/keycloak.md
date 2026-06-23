# Keycloak Local IAM

This project starts a public-safe Keycloak instance with a custom `local-platform` realm.

本專案會啟動一個公開安全的 Keycloak，並匯入客製化的 `local-platform` realm。

## Services

| Service | URL | Demo credential |
|---|---|---|
| Custom Admin Console | `http://localhost:5080/admin/` | In-memory lab state |
| Swagger UI | `http://localhost:5080/swagger` | N/A |
| IAM API | `http://localhost:5080` | Uses API demo header or app integration metadata |
| Keycloak Admin | `http://localhost:18080/admin` | `admin` / `local-dev-admin-password` |
| Realm metadata | `http://localhost:18080/realms/local-platform/.well-known/openid-configuration` | N/A |
| Account console | `http://localhost:18080/realms/local-platform/account` | Demo users below |

## Admin Console vs. Keycloak Admin

The custom admin console at `http://localhost:5080/admin/` is the easiest place to demo day-to-day IAM operations:

- Search members and inspect current status.
- Edit demo profile fields and attributes.
- Add or remove blacklist state.
- Assign or revoke roles in the API lab state.
- Add or remove resource relationships.
- Run access checks and compare allow / deny decisions.

Keycloak Admin remains the place to inspect realm configuration, clients, groups, demo users, token claims, and the login theme. The custom admin console edits the .NET API in-memory lab catalog, so its changes are reset when the API restarts or when the user clicks Reset Demo Data.

中文說明：Keycloak 管理後台用來展示 realm/client/group/user/token/theme；客製管理台則用來展示會員、黑名單、角色、資源關聯與授權測試。兩者故意分開，方便看清楚 IdP 設定與應用端授權模型的邊界。

## Realm Content

Roles:

- `platform-admin`
- `ops-viewer`
- `tenant-admin`
- `teacher`
- `parent`
- `service-client`

Clients:

- `local-platform-spa`: browser public client with PKCE.
- `ops-console`: operations public client with PKCE.
- `iam-api-cli`: local-only token testing client using password grant.

Demo users all use the intentionally public local password `LocalDemo123!`:

| Username | Group | IAM role intent |
|---|---|---|
| `internal-admin` | `/platform-admins` | Platform administrator |
| `ops-viewer` | `/ops-viewers` | Read-only operator |
| `academy-owner` | `/tenants/academy-north/tenant-admins` | Tenant administrator |
| `teacher-amy` | `/tenants/academy-north/teachers` | Teacher assigned to `class-math-101` |
| `parent-lee` | `/tenants/academy-north/parents` | Guardian of `student-001` |

## Token Test

```bash
curl -s -X POST "http://localhost:18080/realms/local-platform/protocol/openid-connect/token" \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "client_id=iam-api-cli" \
  -d "grant_type=password" \
  -d "username=teacher-amy" \
  -d "password=LocalDemo123!"
```

## Public Safety

The passwords in this file are local demo credentials, not production secrets. Replace all credentials and client settings before adapting this stack for a real environment.
