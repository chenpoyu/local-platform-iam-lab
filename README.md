# Local Platform IAM Lab

> 英文版：[README.en.md](README.en.md)

這是一個可公開放在 GitHub 的 IAM/RDBAC Lab。專案以 Docker Compose 啟動 Postgres、Keycloak、客製化 `local-platform` realm，以及 ASP.NET Core 10 IAM API，並提供中文會員與權限管理台與 Scalar API 文件。

## 目標

- 一鍵啟動本機 IAM stack：Postgres、Keycloak、.NET IAM API。
- Keycloak 客製內容：realm、clients、roles、groups、demo users、token claims、登入 theme。
- 基礎 IAM 關聯：realm、client、tenant、account、role、permission。
- RBAC 關聯：account -> role -> permission。
- RDBAC 授權：在角色之外加入 tenant、resource、guardian relationship 等條件。
- 中文會員與權限管理台：可搜尋會員、調整帳號屬性、管理黑名單、指派或撤回角色、建立或移除資源關聯，並即時測試授權結果。
- Scalar/OpenAPI：展示 API 與管理端點。
- 公開安全：不提交真實密碼、client secret、token、私鑰、webhook URL 或真實個資。

本 Lab 將 **RDBAC** 定義為「Role + Domain/Resource Based Access Control」：角色授權必須同時符合租戶或資源邊界。

## 快速開始

```bash
docker compose up --build
```

啟動後服務：

| 服務 | URL |
|---|---|
| 會員與權限管理台 | `http://localhost:5080/admin/` |
| API 文件 (Scalar) | `http://localhost:5080/scalar/v1` |
| .NET IAM API | `http://localhost:5080` |
| Keycloak Admin | `http://localhost:18080/admin` |
| Keycloak Realm Metadata | `http://localhost:18080/realms/local-platform/.well-known/openid-configuration` |
| Keycloak Account Console | `http://localhost:18080/realms/local-platform/account` |

本機 demo 管理帳號：

```text
admin / local-dev-admin-password
```

Realm demo users 都使用公開 demo 密碼：

```text
LocalDemo123!
```

| Username | 角色意圖 |
|---|---|
| `internal-admin` | `platform-admin` |
| `ops-viewer` | `ops-viewer` |
| `academy-owner` | `academy-north` 的 `tenant-admin` |
| `teacher-amy` | `class-math-101` 的 `teacher` |
| `parent-lee` | `student-001` 的 `parent` / guardian |

## 管理台操作

管理台首頁是實際可操作的會員與權限工作區，不是單純的 API 表單集合：

- 會員目錄：搜尋名稱、帳號、Email，快速查看 realm、角色數、有效權限數與黑名單狀態。
- 會員資料：修改顯示名稱、Email、啟用狀態與 demo attributes。
- 黑名單：停用會員並寫入 `blacklist_status=blocked`、`blacklist_reason`、`blacklist_at`；授權評估會因帳號停用而拒絕。
- 角色與權限：查看目前角色、角色邊界、有效權限，並可指派或撤回角色。
- 資源關聯：建立或移除 `guardian`、`instructor`、`owner` 等資源關聯。
- 授權測試：使用預設情境或自訂帳號、權限、租戶、資源來確認 allow / deny。
- 常用任務：右側任務入口可直接切換到會員管理、黑名單、權限設定、資源關聯與授權測試。

## 展示流程

1. 開啟會員與權限管理台：`http://localhost:5080/admin/`
2. 在「會員目錄」搜尋並選擇 `teacher-amy`
3. 到「角色與權限」查看 `teacher` 角色、`class-math-101` 邊界與有效權限
4. 到「授權測試」執行「教師管理數學班」與「教師管理未指派班級」情境，比較 allow / deny
5. 到「黑名單」暫時停用會員，確認授權評估會拒絕，再按「重設 Demo 資料」還原
6. 開啟 API 文件 (Scalar)：`http://localhost:5080/scalar/v1`
7. 開啟 Keycloak Admin 查看 `local-platform` realm

詳細展示流程見 [docs/lab-showcase.md](docs/lab-showcase.md)。

## 常用 API 測試

```bash
curl http://localhost:5080/healthz
curl http://localhost:5080/api/catalog
curl http://localhost:5080/api/integration/keycloak
curl http://localhost:5080/api/admin/overview
curl -H "X-Demo-Account: teacher-amy" "http://localhost:5080/api/me?tenantId=academy-north"
```

取得 Keycloak demo token：

```bash
curl -s -X POST "http://localhost:18080/realms/local-platform/protocol/openid-connect/token" \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "client_id=iam-api-cli" \
  -d "grant_type=password" \
  -d "username=teacher-amy" \
  -d "password=LocalDemo123!"
```

授權評估範例：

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

## 主要端點

| Endpoint | 說明 |
|---|---|
| `GET /api/catalog` | 查詢 IAM catalog 摘要 |
| `GET /api/accounts` | 查詢 demo 帳號 |
| `GET /api/roles` | 查詢角色 |
| `GET /api/permissions` | 查詢權限 |
| `GET /api/relationships/account-roles` | 查詢 account-role 關聯 |
| `GET /api/relationships/role-permissions` | 查詢 role-permission 關聯 |
| `GET /api/relationships/account-resources` | 查詢 account-resource relationship |
| `GET /api/integration/keycloak` | 查詢 Keycloak 串接資訊 |
| `GET /api/admin/overview` | 查詢管理台需要的 Lab state |
| `PATCH /api/admin/accounts/{accountId}` | 調整 demo account 屬性與啟用狀態 |
| `PUT /api/admin/role-assignments` | 新增或更新 demo role assignment |
| `POST /api/admin/role-assignments/delete` | 移除 demo role assignment |
| `PUT /api/admin/resource-relationships` | 新增或更新 demo resource relationship |
| `POST /api/admin/resource-relationships/delete` | 移除 demo resource relationship |
| `POST /api/access/evaluate` | 用指定帳號評估權限 |
| `POST /api/access/check-current` | 用 `X-Demo-Account` 評估目前模擬身分 |
| `GET /api/me` | 查詢目前模擬身分、角色與有效權限 |

## RDBAC 範例

- `platform-admin`：全平台權限，condition 為 `None`。
- `tenant-admin`：只能管理指派租戶，condition 為 `SameTenant`。
- `teacher`：只能操作被指派 class，condition 為 `AssignedResource`。
- `parent`：只能讀取有 guardian relationship 的 student，condition 為 `GuardianOfStudent`。

管理台調整的是 .NET API 的記憶體內 Lab 狀態，適合展示 RDBAC 條件變更；重新啟動 API container 或按「重設 Demo 資料」會回到初始種子資料。Keycloak realm 種子資料與登入資料可在 Keycloak 管理後台查看。

黑名單是 demo 管理能力：管理台會停用 account 並把封鎖原因寫入 attributes；授權 evaluator 只要看到 account disabled 就會拒絕。正式產品通常會把黑名單、審核紀錄與操作者資訊存入獨立資料表或 audit log。

## 文件

- RDBAC 模型：[docs/rdbac-model.md](docs/rdbac-model.md)
- Keycloak 設定：[docs/keycloak.md](docs/keycloak.md)
- 展示流程：[docs/lab-showcase.md](docs/lab-showcase.md)
- RDBMS schema 參考：[docs/schema.sql](docs/schema.sql)

## 只跑 .NET API

```bash
dotnet restore
dotnet run --project src/LocalPlatform.IamLab.Api --urls http://localhost:5080
```

## 驗證

```bash
scripts/smoke-test.sh
```

Smoke test 會檢查 API、OpenAPI 文件、會員與權限管理台、Keycloak token、RDBAC allow/deny。

## 公開安全原則

- `.env`、`.env.*` 已被 `.gitignore` 排除，只有 `.env.example` 可提交。
- Compose 內的密碼是本機 demo 值，已公開標示，不能用於正式環境。
- Demo email 使用 `example.com`。
- 不提交真實密碼、client secret、token、私鑰、憑證、webhook URL。
- 真實環境請使用環境變數、secret manager 或雲端平台 secret storage。
