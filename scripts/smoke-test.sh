#!/usr/bin/env bash
set -euo pipefail

BASE_URL="${BASE_URL:-http://localhost:5080}"
KEYCLOAK_URL="${KEYCLOAK_URL:-http://localhost:18080}"
KEYCLOAK_REALM="${KEYCLOAK_REALM:-local-platform}"
KEYCLOAK_DEMO_USER="${KEYCLOAK_DEMO_USER:-teacher-amy}"
KEYCLOAK_DEMO_PASSWORD="${KEYCLOAK_DEMO_PASSWORD:-LocalDemo123!}"

curl --fail --silent "${BASE_URL}/healthz" >/dev/null
curl --fail --silent "${BASE_URL}/openapi/v1.json" | grep --quiet '"openapi"'
curl --fail --silent --location "${BASE_URL}/admin/" | grep --quiet '本機平台 IAM Lab 管理台'
curl --fail --silent "${BASE_URL}/api/admin/overview" | grep --quiet '"showcase"'
curl --fail --silent "${KEYCLOAK_URL}/realms/${KEYCLOAK_REALM}/.well-known/openid-configuration" >/dev/null

curl --fail --silent \
  --request POST \
  --header "Content-Type: application/x-www-form-urlencoded" \
  --data "client_id=iam-api-cli" \
  --data "grant_type=password" \
  --data "username=${KEYCLOAK_DEMO_USER}" \
  --data "password=${KEYCLOAK_DEMO_PASSWORD}" \
  "${KEYCLOAK_URL}/realms/${KEYCLOAK_REALM}/protocol/openid-connect/token" \
  | grep --quiet '"access_token"'

curl --fail --silent \
  --header "Content-Type: application/json" \
  --data '{
    "accountId": "teacher-amy",
    "permissionId": "learning.classes.manage",
    "tenantId": "academy-north",
    "resourceType": "class",
    "resourceId": "class-math-101"
  }' \
  "${BASE_URL}/api/access/evaluate" | grep --quiet '"allowed"[[:space:]]*:[[:space:]]*true'

curl --fail --silent \
  --header "Content-Type: application/json" \
  --data '{
    "accountId": "teacher-amy",
    "permissionId": "learning.classes.manage",
    "tenantId": "academy-north",
    "resourceType": "class",
    "resourceId": "class-science-201"
  }' \
  "${BASE_URL}/api/access/evaluate" | grep --quiet '"allowed"[[:space:]]*:[[:space:]]*false'

echo "Smoke tests passed against ${BASE_URL} and ${KEYCLOAK_URL}/realms/${KEYCLOAK_REALM}"
