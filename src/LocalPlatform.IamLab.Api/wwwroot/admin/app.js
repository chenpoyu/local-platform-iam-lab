const state = {
  overview: null,
  selectedAccountId: null,
  activePanel: "profile",
  accountSearch: ""
};

const $ = (id) => document.getElementById(id);

const panelTitles = {
  profile: "會員資料",
  blacklist: "黑名單",
  roles: "角色與權限",
  relationships: "資源關聯",
  access: "授權測試"
};

const scopeLabels = {
  Platform: "平台",
  Tenant: "租戶",
  Resource: "資源",
  Service: "服務"
};

const conditionLabels = {
  None: "不限邊界",
  SameTenant: "同租戶",
  AssignedResource: "指定資源",
  GuardianOfStudent: "監護關聯"
};

const taskItems = [
  { panel: "profile", title: "管理會員資料", detail: "姓名、Email、啟用狀態" },
  { panel: "blacklist", title: "加入或移出黑名單", detail: "停用帳號並保留原因" },
  { panel: "roles", title: "設定角色權限", detail: "指派角色、撤回角色、看有效權限" },
  { panel: "relationships", title: "設定資源關聯", detail: "班級、學生、監護或教學關係" },
  { panel: "access", title: "測試授權結果", detail: "用指定情境確認 allow / deny" }
];

const accessPresets = [
  {
    label: "教師管理數學班",
    accountId: "teacher-amy",
    permissionId: "learning.classes.manage",
    tenantId: "academy-north",
    resourceType: "class",
    resourceId: "class-math-101"
  },
  {
    label: "教師管理未指派班級",
    accountId: "teacher-amy",
    permissionId: "learning.classes.manage",
    tenantId: "academy-north",
    resourceType: "class",
    resourceId: "class-science-201"
  },
  {
    label: "家長讀取學生",
    accountId: "parent-lee",
    permissionId: "learning.students.read",
    tenantId: "academy-north",
    resourceType: "student",
    resourceId: "student-001"
  },
  {
    label: "租戶管理會員",
    accountId: "academy-owner",
    permissionId: "identity.accounts.manage",
    tenantId: "academy-north",
    resourceType: "",
    resourceId: ""
  }
];

async function request(path, options = {}) {
  const response = await fetch(path, {
    headers: {
      "Content-Type": "application/json",
      ...(options.headers || {})
    },
    ...options
  });

  if (!response.ok) {
    const text = await response.text();
    throw new Error(text || `${response.status} ${response.statusText}`);
  }

  if (response.status === 204) {
    return null;
  }

  return response.json();
}

function showToast(message) {
  const toast = $("toast");
  toast.textContent = message;
  toast.classList.add("visible");
  window.clearTimeout(showToast.timeout);
  showToast.timeout = window.setTimeout(() => toast.classList.remove("visible"), 2600);
}

function escapeHtml(value) {
  return String(value ?? "").replace(/[&<>"']/g, (char) => ({
    "&": "&amp;",
    "<": "&lt;",
    ">": "&gt;",
    "\"": "&quot;",
    "'": "&#39;"
  }[char]));
}

function attrsToText(attributes) {
  return Object.entries(attributes || {})
    .sort(([left], [right]) => left.localeCompare(right))
    .map(([key, value]) => `${key}=${value}`)
    .join("\n");
}

function textToAttrs(text) {
  return text
    .split(/\r?\n/)
    .map((line) => line.trim())
    .filter(Boolean)
    .reduce((attributes, line) => {
      const separator = line.indexOf("=");
      if (separator < 0) {
        attributes[line] = "";
        return attributes;
      }

      const key = line.slice(0, separator).trim();
      if (key) {
        attributes[key] = line.slice(separator + 1).trim();
      }

      return attributes;
    }, {});
}

function selectedAccount() {
  if (!state.overview) {
    return null;
  }

  return state.overview.accounts.find((row) => row.account.id === state.selectedAccountId)
    || state.overview.accounts[0]
    || null;
}

function roleById(roleId) {
  return state.overview?.roles.find((role) => role.id === roleId) || null;
}

function accountDisplay(row) {
  return `${row.account.displayName} (${row.account.username})`;
}

function inferTenant(row) {
  return row?.attributes?.tenant_id
    || row?.roles?.find((role) => role.tenantId)?.tenantId
    || row?.relationships?.find((relationship) => relationship.tenantId)?.tenantId
    || "academy-north";
}

function isBlacklisted(row) {
  const status = String(row?.attributes?.blacklist_status || "").toLowerCase();
  return status === "blocked" || status === "blacklisted" || row?.account?.enabled === false;
}

function statusLabel(row) {
  if (isBlacklisted(row)) {
    return "黑名單";
  }

  return row?.account?.enabled ? "正常" : "停用";
}

function initials(name) {
  const parts = String(name || "--").trim().split(/\s+/).filter(Boolean);
  return (parts[0]?.[0] || "-") + (parts[1]?.[0] || "");
}

function boundaryText(row) {
  const parts = [];
  if (row.tenantId) {
    parts.push(row.tenantId);
  }
  if (row.resourceType || row.resourceId) {
    parts.push([row.resourceType, row.resourceId].filter(Boolean).join(":"));
  }

  return parts.length ? parts.join(" / ") : "全平台";
}

function appendOption(select, value, label) {
  const option = document.createElement("option");
  option.value = value ?? "";
  option.textContent = label;
  select.appendChild(option);
}

function fillSelect(select, rows, valueSelector, labelSelector, selectedValue) {
  select.innerHTML = "";
  rows.forEach((row) => appendOption(select, valueSelector(row), labelSelector(row)));

  if (selectedValue !== undefined && selectedValue !== null) {
    select.value = selectedValue;
  }
}

function fillTenantSelect(id, selectedValue, includeBlank = true) {
  const select = $(id);
  select.innerHTML = "";

  if (includeBlank) {
    appendOption(select, "", "全平台 / 不指定");
  }

  state.overview.tenants.forEach((tenant) => {
    appendOption(select, tenant.id, `${tenant.displayName} (${tenant.id})`);
  });

  select.value = selectedValue || (includeBlank ? "" : state.overview.tenants[0]?.id || "");
}

function filteredAccounts() {
  const keyword = state.accountSearch.trim().toLowerCase();
  if (!keyword) {
    return state.overview.accounts;
  }

  return state.overview.accounts.filter((row) => {
    const haystack = [
      row.account.id,
      row.account.username,
      row.account.displayName,
      row.account.email,
      row.account.realmId,
      ...row.roles.map((role) => role.roleName),
      ...Object.values(row.attributes || {})
    ].join(" ").toLowerCase();

    return haystack.includes(keyword);
  });
}

function renderSummary() {
  const accounts = state.overview.accounts;
  const blacklisted = accounts.filter(isBlacklisted).length;
  const enabled = accounts.filter((row) => row.account.enabled && !isBlacklisted(row)).length;
  const rows = [
    { label: "會員", value: state.overview.summary.accounts, detail: `${enabled} 正常 / ${blacklisted} 黑名單` },
    { label: "角色", value: state.overview.summary.roles, detail: `${state.overview.summary.assignments} 筆指派` },
    { label: "權限", value: state.overview.summary.permissions, detail: "有效權限即時計算" },
    { label: "租戶", value: state.overview.summary.tenants, detail: "平台與校區邊界" },
    { label: "資源關聯", value: state.overview.summary.relationships, detail: "班級、學生、監護" },
    { label: "Realm", value: state.overview.summary.realms, detail: `${state.overview.summary.clients} 個 client` }
  ];

  $("summaryGrid").innerHTML = rows
    .map((row) => `
      <div class="metric">
        <strong>${escapeHtml(row.value)}</strong>
        <span>${escapeHtml(row.label)}</span>
        <small>${escapeHtml(row.detail)}</small>
      </div>
    `)
    .join("");
}

function renderAccounts() {
  const list = $("accountList");
  const rows = filteredAccounts();
  $("accountCountLabel").textContent = `${rows.length} / ${state.overview.accounts.length} 位會員`;
  list.innerHTML = "";

  if (!rows.length) {
    list.innerHTML = `<div class="empty-state">沒有符合的會員</div>`;
    return;
  }

  rows.forEach((row) => {
    const button = document.createElement("button");
    const selected = row.account.id === state.selectedAccountId;
    const blacklisted = isBlacklisted(row);
    button.type = "button";
    button.className = `account-row${selected ? " selected" : ""}`;
    button.innerHTML = `
      <span class="account-main">
        <strong>${escapeHtml(row.account.displayName)}</strong>
        <span>${escapeHtml(row.account.username)} · ${escapeHtml(row.account.email)}</span>
        <span class="account-tags">
          <em>${escapeHtml(row.account.realmId)}</em>
          <em>${escapeHtml(row.roles.length)} 角色</em>
          <em>${escapeHtml(row.effectivePermissions.length)} 權限</em>
        </span>
      </span>
      <span class="status-pill ${blacklisted ? "danger" : "allow"}">${escapeHtml(statusLabel(row))}</span>
    `;
    button.addEventListener("click", () => {
      state.selectedAccountId = row.account.id;
      render();
    });
    list.appendChild(button);
  });
}

function renderAccountEditor() {
  const row = selectedAccount();
  if (!row) {
    return;
  }

  const blacklisted = isBlacklisted(row);
  state.selectedAccountId = row.account.id;
  $("selectedAccountBadge").textContent = row.account.username;
  $("displayNameInput").value = row.account.displayName;
  $("emailInput").value = row.account.email;
  $("accountIdInput").value = row.account.id;
  $("enabledInput").checked = row.account.enabled;
  $("attributesInput").value = attrsToText(row.attributes);

  $("memberAvatar").textContent = initials(row.account.displayName).toUpperCase();
  $("memberRealm").textContent = `${row.account.realmId} realm`;
  $("selectedAccountName").textContent = row.account.displayName;
  $("selectedAccountMeta").textContent = `${row.account.username} · ${row.account.email} · ${row.account.type}`;

  $("quickBlockBtn").classList.toggle("hidden", blacklisted);
  $("quickUnblockBtn").classList.toggle("hidden", !blacklisted);
  $("blacklistStatusLabel").textContent = blacklisted ? "目前在黑名單" : "目前可使用";
  $("blacklistReasonInput").value = row.attributes.blacklist_reason || "";
  $("blockBtn").disabled = blacklisted;
  $("unblockBtn").disabled = !blacklisted;
  $("blacklistImpact").textContent = blacklisted
    ? "此會員目前停用，授權檢查會拒絕。"
    : "送出後會停用會員並寫入 blacklist_status=blocked。";

  renderStatusStrip(row);
}

function renderStatusStrip(row) {
  const chips = [
    { label: statusLabel(row), tone: isBlacklisted(row) ? "danger" : "allow" },
    { label: `${row.roles.length} 個角色`, tone: "" },
    { label: `${row.effectivePermissions.length} 個有效權限`, tone: "" },
    { label: `${row.relationships.length} 個資源關聯`, tone: "" },
    { label: inferTenant(row), tone: "" }
  ];

  $("statusStrip").innerHTML = chips
    .map((chip) => `<span class="status-chip ${chip.tone}">${escapeHtml(chip.label)}</span>`)
    .join("");
}

function renderForms() {
  const accounts = state.overview.accounts;
  const selected = selectedAccount();
  const accountId = selected?.account.id;
  const tenantId = inferTenant(selected);
  const accountLabel = (row) => `${row.account.displayName} · ${row.account.username}`;

  fillSelect($("assignmentAccount"), accounts, (row) => row.account.id, accountLabel, accountId);
  fillSelect($("relationshipAccount"), accounts, (row) => row.account.id, accountLabel, accountId);
  fillSelect($("accessAccount"), accounts, (row) => row.account.username, accountLabel, selected?.account.username);
  fillSelect(
    $("assignmentRole"),
    state.overview.roles,
    (role) => role.id,
    (role) => `${role.displayName} · ${scopeLabels[role.scope] || role.scope}`,
    selected?.roles[0]?.roleId || "tenant-admin"
  );
  fillSelect(
    $("accessPermission"),
    state.overview.permissions,
    (permission) => permission.id,
    (permission) => `${permission.id} · ${permission.description}`,
    selected?.effectivePermissions[0]?.permissionId || "learning.classes.manage"
  );

  fillTenantSelect("assignmentTenant", selected?.roles[0]?.tenantId || tenantId);
  fillTenantSelect("relationshipTenant", tenantId, false);
  fillTenantSelect("accessTenant", tenantId);

  $("assignmentResourceType").value = selected?.roles[0]?.resourceType || "class";
  $("assignmentResourceId").value = selected?.roles[0]?.resourceId || "class-math-101";
  $("relationshipRelation").value = selected?.relationships[0]?.relation || "guardian";
  $("relationshipResourceType").value = selected?.relationships[0]?.resourceType || "student";
  $("relationshipResourceId").value = selected?.relationships[0]?.resourceId || "student-001";
  $("accessResourceType").value = selected?.roles[0]?.resourceType || "class";
  $("accessResourceId").value = selected?.roles[0]?.resourceId || "class-math-101";

  renderAssignmentScopeHint();
}

function renderAssignmentScopeHint() {
  const role = roleById($("assignmentRole").value);
  if (!role) {
    return;
  }

  const resourceType = $("assignmentResourceType");
  const resourceId = $("assignmentResourceId");
  const tenant = $("assignmentTenant");

  tenant.disabled = role.scope === "Platform" || role.scope === "Service";
  resourceType.disabled = role.scope !== "Resource";
  resourceId.disabled = role.scope !== "Resource";

  if (role.scope === "Platform" || role.scope === "Service") {
    tenant.value = "";
    resourceType.value = "";
    resourceId.value = "";
  }

  if (role.scope === "Tenant") {
    resourceType.value = "";
    resourceId.value = "";
  }

  $("roleScopeHint").textContent = `${scopeLabels[role.scope] || role.scope}角色 · ${role.description}`;
}

function renderRoleList() {
  const row = selectedAccount();
  const list = $("roleList");
  $("roleCountLabel").textContent = `${row.roles.length} 筆`;

  if (!row.roles.length) {
    list.innerHTML = `<div class="empty-state">尚未指派角色</div>`;
    return;
  }

  list.innerHTML = row.roles
    .map((role) => `
      <article class="entity-card">
        <div>
          <strong>${escapeHtml(role.roleName)}</strong>
          <span>${escapeHtml(role.roleId)} · ${escapeHtml(scopeLabels[role.scope] || role.scope)}</span>
          <small>${escapeHtml(boundaryText(role))}</small>
        </div>
        <button type="button" class="link-danger" data-remove-role="${escapeHtml(role.roleId)}">撤回</button>
      </article>
    `)
    .join("");
}

function renderPermissionList() {
  const row = selectedAccount();
  const list = $("permissionList");
  $("permissionCountLabel").textContent = `${row.effectivePermissions.length} 筆`;

  if (!row.effectivePermissions.length) {
    list.innerHTML = `<div class="empty-state">沒有有效權限</div>`;
    return;
  }

  list.innerHTML = `
    <div class="permission-header">
      <span>權限</span>
      <span>來源角色</span>
      <span>條件</span>
      <span>邊界</span>
    </div>
    ${row.effectivePermissions.map((permission) => `
      <div class="permission-row">
        <strong>${escapeHtml(permission.permissionId)}</strong>
        <span>${escapeHtml(permission.roleName)}</span>
        <span>${escapeHtml(conditionLabels[permission.condition] || permission.condition)}</span>
        <span>${escapeHtml(boundaryText(permission))}</span>
      </div>
    `).join("")}
  `;
}

function renderRelationshipList() {
  const row = selectedAccount();
  const list = $("relationshipList");
  $("relationshipCountLabel").textContent = `${row.relationships.length} 筆`;

  if (!row.relationships.length) {
    list.innerHTML = `<div class="empty-state">尚未建立資源關聯</div>`;
    return;
  }

  list.innerHTML = row.relationships
    .map((relationship, index) => `
      <article class="entity-card">
        <div>
          <strong>${escapeHtml(relationship.relation)}</strong>
          <span>${escapeHtml(relationship.tenantId)}</span>
          <small>${escapeHtml(relationship.resourceType)}:${escapeHtml(relationship.resourceId)}</small>
        </div>
        <button type="button" class="link-danger" data-remove-relationship="${index}">移除</button>
      </article>
    `)
    .join("");
}

function renderTaskRail() {
  $("taskList").innerHTML = taskItems
    .map((item) => `
      <button type="button" class="task-button${state.activePanel === item.panel ? " active" : ""}" data-panel="${escapeHtml(item.panel)}">
        <strong>${escapeHtml(item.title)}</strong>
        <span>${escapeHtml(item.detail)}</span>
      </button>
    `)
    .join("");
}

function renderAccessPresets() {
  $("presetList").innerHTML = accessPresets
    .map((preset, index) => `
      <button type="button" class="preset-button" data-preset="${index}">
        ${escapeHtml(preset.label)}
      </button>
    `)
    .join("");
}

function renderShowcase() {
  const list = $("showcaseList");
  list.innerHTML = "";

  state.overview.showcase.forEach((item) => {
    const node = document.createElement("div");
    node.className = "showcase-item";
    node.innerHTML = `
      <strong>${escapeHtml(item.title)}</strong>
      <span class="muted">${escapeHtml(item.detail)}</span>
      <a href="${escapeHtml(item.href)}">開啟</a>
    `;
    list.appendChild(node);
  });

  $("keycloakAdminLink").href = state.overview.keycloak.externalAuthority.replace(/\/realms\/.*$/, "/admin");
}

function renderPanels() {
  document.querySelectorAll(".operation-panel").forEach((panel) => {
    panel.classList.toggle("active", panel.id === `panel-${state.activePanel}`);
  });

  document.querySelectorAll("[data-panel]").forEach((button) => {
    button.classList.toggle("active", button.dataset.panel === state.activePanel);
    if (button.classList.contains("tab-button")) {
      button.setAttribute("aria-pressed", button.dataset.panel === state.activePanel ? "true" : "false");
    }
  });
}

function render() {
  if (!state.overview) {
    return;
  }

  renderSummary();
  renderAccounts();
  renderAccountEditor();
  renderForms();
  renderRoleList();
  renderPermissionList();
  renderRelationshipList();
  renderTaskRail();
  renderAccessPresets();
  renderShowcase();
  renderPanels();
}

async function loadOverview() {
  state.overview = await request("/api/admin/overview");
  const stillExists = state.overview.accounts.some((row) => row.account.id === state.selectedAccountId);
  if ((!state.selectedAccountId || !stillExists) && state.overview.accounts.length) {
    state.selectedAccountId = state.overview.accounts[0].account.id;
  }
  render();
}

function setActivePanel(panel) {
  if (!panelTitles[panel]) {
    return;
  }

  state.activePanel = panel;
  renderPanels();
  renderTaskRail();
}

async function saveAccount(event) {
  event.preventDefault();
  const accountId = state.selectedAccountId;
  if (!accountId) {
    return;
  }

  await request(`/api/admin/accounts/${encodeURIComponent(accountId)}`, {
    method: "PATCH",
    body: JSON.stringify({
      displayName: $("displayNameInput").value,
      email: $("emailInput").value,
      enabled: $("enabledInput").checked,
      attributes: textToAttrs($("attributesInput").value)
    })
  });

  await loadOverview();
  showToast("會員資料已儲存");
}

async function updateBlacklist(blocked, reason = "") {
  const row = selectedAccount();
  if (!row) {
    return;
  }

  const attributes = { ...(row.attributes || {}) };
  if (blocked) {
    attributes.blacklist_status = "blocked";
    attributes.blacklist_reason = reason.trim() || "manual-block";
    attributes.blacklist_at = new Date().toISOString();
  } else {
    attributes.blacklist_status = "clear";
    delete attributes.blacklist_reason;
    delete attributes.blacklist_at;
  }

  await request(`/api/admin/accounts/${encodeURIComponent(row.account.id)}`, {
    method: "PATCH",
    body: JSON.stringify({
      displayName: row.account.displayName,
      email: row.account.email,
      enabled: !blocked,
      attributes
    })
  });

  await loadOverview();
  setActivePanel("blacklist");
  showToast(blocked ? "已加入黑名單" : "已解除封鎖");
}

async function applyAssignment(event) {
  event.preventDefault();

  await request("/api/admin/role-assignments", {
    method: "PUT",
    body: JSON.stringify({
      accountId: $("assignmentAccount").value,
      roleId: $("assignmentRole").value,
      tenantId: $("assignmentTenant").value,
      resourceType: $("assignmentResourceType").value,
      resourceId: $("assignmentResourceId").value,
      source: "admin-ui"
    })
  });

  state.selectedAccountId = $("assignmentAccount").value;
  await loadOverview();
  setActivePanel("roles");
  showToast("角色已套用");
}

async function removeRoleAssignment(roleId) {
  const row = selectedAccount();
  if (!row) {
    return;
  }

  await request("/api/admin/role-assignments/delete", {
    method: "POST",
    body: JSON.stringify({
      accountId: row.account.id,
      roleId
    })
  });

  await loadOverview();
  setActivePanel("roles");
  showToast("角色已撤回");
}

async function applyRelationship(event) {
  event.preventDefault();

  await request("/api/admin/resource-relationships", {
    method: "PUT",
    body: JSON.stringify({
      accountId: $("relationshipAccount").value,
      relation: $("relationshipRelation").value,
      tenantId: $("relationshipTenant").value,
      resourceType: $("relationshipResourceType").value,
      resourceId: $("relationshipResourceId").value
    })
  });

  state.selectedAccountId = $("relationshipAccount").value;
  await loadOverview();
  setActivePanel("relationships");
  showToast("資源關聯已建立");
}

async function removeRelationship(index) {
  const row = selectedAccount();
  const relationship = row?.relationships[index];
  if (!relationship) {
    return;
  }

  await request("/api/admin/resource-relationships/delete", {
    method: "POST",
    body: JSON.stringify({
      accountId: row.account.id,
      relation: relationship.relation,
      tenantId: relationship.tenantId,
      resourceType: relationship.resourceType,
      resourceId: relationship.resourceId
    })
  });

  await loadOverview();
  setActivePanel("relationships");
  showToast("資源關聯已移除");
}

async function runAccessCheck(event) {
  event.preventDefault();

  const result = await request("/api/access/evaluate", {
    method: "POST",
    body: JSON.stringify({
      accountId: $("accessAccount").value,
      permissionId: $("accessPermission").value,
      tenantId: $("accessTenant").value,
      resourceType: $("accessResourceType").value,
      resourceId: $("accessResourceId").value
    })
  });

  const badge = $("decisionBadge");
  badge.textContent = result.allowed ? "允許" : "拒絕";
  badge.className = `badge ${result.allowed ? "allow" : "deny"}`;

  const summary = $("accessResultSummary");
  summary.className = `decision-panel ${result.allowed ? "allow" : "deny"}`;
  summary.innerHTML = `
    <strong>${result.allowed ? "允許通過" : "拒絕存取"}</strong>
    <span>${escapeHtml(result.reasons.join(" "))}</span>
  `;

  $("accessResult").textContent = JSON.stringify(result, null, 2);
}

function applyAccessPreset(index) {
  const preset = accessPresets[index];
  if (!preset) {
    return;
  }

  setActivePanel("access");
  $("accessAccount").value = preset.accountId;
  $("accessPermission").value = preset.permissionId;
  $("accessTenant").value = preset.tenantId;
  $("accessResourceType").value = preset.resourceType;
  $("accessResourceId").value = preset.resourceId;
}

async function resetDemoData() {
  await request("/api/admin/reset", { method: "POST", body: "{}" });
  state.selectedAccountId = null;
  await loadOverview();
  showToast("Demo 資料已重設");
}

function bindEvents() {
  $("refreshBtn").addEventListener("click", loadOverview);
  $("resetBtn").addEventListener("click", resetDemoData);
  $("accountForm").addEventListener("submit", saveAccount);
  $("blacklistForm").addEventListener("submit", (event) => {
    event.preventDefault();
    updateBlacklist(true, $("blacklistReasonInput").value).catch((error) => showToast(error.message));
  });
  $("unblockBtn").addEventListener("click", () => {
    updateBlacklist(false).catch((error) => showToast(error.message));
  });
  $("quickBlockBtn").addEventListener("click", () => {
    setActivePanel("blacklist");
    updateBlacklist(true, $("blacklistReasonInput").value || "quick-block").catch((error) => showToast(error.message));
  });
  $("quickUnblockBtn").addEventListener("click", () => {
    setActivePanel("blacklist");
    updateBlacklist(false).catch((error) => showToast(error.message));
  });
  $("assignmentForm").addEventListener("submit", applyAssignment);
  $("relationshipForm").addEventListener("submit", applyRelationship);
  $("accessForm").addEventListener("submit", runAccessCheck);
  $("assignmentRole").addEventListener("change", renderAssignmentScopeHint);
  $("assignmentAccount").addEventListener("change", (event) => {
    state.selectedAccountId = event.target.value;
    render();
  });
  $("relationshipAccount").addEventListener("change", (event) => {
    state.selectedAccountId = event.target.value;
    render();
  });
  $("accountSearch").addEventListener("input", (event) => {
    state.accountSearch = event.target.value;
    renderAccounts();
  });

  document.addEventListener("click", (event) => {
    const panelButton = event.target.closest("[data-panel]");
    if (panelButton) {
      setActivePanel(panelButton.dataset.panel);
      return;
    }

    const roleButton = event.target.closest("[data-remove-role]");
    if (roleButton) {
      removeRoleAssignment(roleButton.dataset.removeRole).catch((error) => showToast(error.message));
      return;
    }

    const relationshipButton = event.target.closest("[data-remove-relationship]");
    if (relationshipButton) {
      removeRelationship(Number(relationshipButton.dataset.removeRelationship)).catch((error) => showToast(error.message));
      return;
    }

    const presetButton = event.target.closest("[data-preset]");
    if (presetButton) {
      applyAccessPreset(Number(presetButton.dataset.preset));
    }
  });
}

bindEvents();
loadOverview().catch((error) => {
  $("accountList").textContent = "無法載入管理資料。";
  showToast(error.message);
});
