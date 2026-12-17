(() => {
  "use strict";

  const API_ROOT = (window.KCAU_CONFIG?.apiBaseUrl || window.location.origin).replace(/\/$/, "");
  const STATUS_NAMES = {
    1: "Submitted", 2: "Assigned", 3: "InProgress", 4: "AwaitingInformation", 5: "Resolved", 6: "Closed"
  };
  const STATUS_ORDER = ["Submitted", "Assigned", "InProgress", "AwaitingInformation", "Resolved", "Closed"];
  const state = { role: null, view: null, categories: [], queue: [], dashboard: null, busy: false };
  const $ = (selector, root = document) => root.querySelector(selector);
  const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, char => ({
    "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
  })[char]);

  class ApiError extends Error {
    constructor(status, message, payload) { super(message); this.status = status; this.payload = payload; }
  }

  function token(name) { return sessionStorage.getItem(`kcau.${name}`); }
  function saveTokens(payload) {
    if (payload?.accessToken) sessionStorage.setItem("kcau.accessToken", payload.accessToken);
    if (payload?.refreshToken) sessionStorage.setItem("kcau.refreshToken", payload.refreshToken);
  }
  function clearSession() {
    sessionStorage.removeItem("kcau.accessToken");
    sessionStorage.removeItem("kcau.refreshToken");
    state.role = null;
    state.view = null;
    state.categories = [];
    state.queue = [];
    state.dashboard = null;
    $("#portal-view").hidden = true;
    $("#login-view").hidden = false;
    $("#header-session").hidden = true;
    $("#portal-content").replaceChildren();
  }

  function responseMessage(payload, status) {
    if (payload?.detail) return payload.detail;
    if (payload?.title) return payload.title;
    if (payload?.errors) {
      const first = Object.values(payload.errors).flat().find(Boolean);
      if (first) return first;
    }
    if (status === 401) return "Your session has expired. Please sign in again.";
    if (status === 403) return "Your account does not have permission to perform this action.";
    if (status === 404) return "The requested item could not be found.";
    if (status === 409) return "This request cannot move to that status right now. Refresh the list and try again.";
    if (status >= 500) return "The service is temporarily unavailable. Please try again.";
    return "The request could not be completed. Check the details and try again.";
  }

  async function readResponse(response) {
    const text = await response.text();
    if (!text) return null;
    try { return JSON.parse(text); } catch { return { detail: text }; }
  }

  async function refreshAccessToken() {
    const refreshToken = token("refreshToken");
    if (!refreshToken) return false;
    let response;
    try {
      response = await fetch(`${API_ROOT}/api/auth/refresh`, {
        method: "POST",
        headers: { "Content-Type": "application/json", Accept: "application/json" },
        body: JSON.stringify({ refreshToken })
      });
    } catch { return false; }
    if (!response.ok) return false;
    saveTokens(await readResponse(response));
    return Boolean(token("accessToken"));
  }

  async function apiRequest(path, options = {}, mayRefresh = true) {
    const headers = new Headers({ Accept: "application/json" });
    if (options.body !== undefined) headers.set("Content-Type", "application/json");
    if (options.auth && token("accessToken")) headers.set("Authorization", `Bearer ${token("accessToken")}`);
    let response;
    try {
      response = await fetch(`${API_ROOT}${path}`, {
        method: options.method || "GET",
        headers,
        body: options.body === undefined ? undefined : JSON.stringify(options.body)
      });
    } catch {
      throw new ApiError(0, `Could not reach the service at ${API_ROOT}. Check that the API is running.`, null);
    }
    if (response.status === 401 && options.auth && mayRefresh && await refreshAccessToken())
      return apiRequest(path, options, false);
    const payload = await readResponse(response);
    if (!response.ok) throw new ApiError(response.status, responseMessage(payload, response.status), payload);
    return payload;
  }

  function showAlert(element, message, kind = "error") {
    element.textContent = message;
    element.className = `alert alert-${kind}`;
    element.hidden = false;
  }
  function clearAlert(element) { element.hidden = true; element.textContent = ""; }
  function statusName(value) {
    const label = typeof value === "number" ? STATUS_NAMES[value] : String(value || "Unknown");
    return STATUS_ORDER.includes(label) ? label : "Unknown";
  }
  function statusClass(value) { return `status-${statusName(value).toLowerCase()}`; }
  function statusBadge(value) { const label = statusName(value); return `<span class="status-badge ${statusClass(value)}">${escapeHtml(label)}</span>`; }
  function formatDate(value) {
    if (!value) return "—";
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? "—" : new Intl.DateTimeFormat(undefined, { dateStyle: "medium", timeStyle: "short" }).format(date);
  }

  async function detectRole() {
    try {
      state.dashboard = await apiRequest("/api/admin/dashboard", { auth: true });
      return "Administrator";
    } catch (error) {
      if (!(error instanceof ApiError) || error.status !== 403) throw error;
    }
    try {
      state.queue = await apiRequest("/api/staff/requests", { auth: true });
      return "Staff";
    } catch (error) {
      if (!(error instanceof ApiError) || error.status !== 403) throw error;
    }
    return "Student";
  }

  async function enterPortal() {
    $("#login-view").hidden = true;
    $("#portal-view").hidden = false;
    $("#header-session").hidden = false;
    $("#session-label").textContent = `${state.role} workspace`;
    $("#workspace-label").textContent = `${state.role.toUpperCase()} WORKSPACE`;
    state.view = state.role === "Administrator" ? "dashboard" : state.role === "Staff" ? "queue" : "student";
    renderNavigation();
    await renderView();
  }

  const navItems = {
    Student: [{ id: "student", label: "Submit a request" }],
    Staff: [{ id: "queue", label: "Request queue" }],
    Administrator: [
      { id: "dashboard", label: "Overview" },
      { id: "queue", label: "Request operations" }
    ]
  };

  function renderNavigation() {
    const nav = $("#workspace-nav");
    nav.innerHTML = (navItems[state.role] || []).map(item =>
      `<button class="nav-tab ${state.view === item.id ? "active" : ""}" type="button" data-view="${item.id}">${item.label}</button>`
    ).join("");
    nav.querySelectorAll("[data-view]").forEach(button => button.addEventListener("click", async () => {
      state.view = button.dataset.view;
      renderNavigation();
      await renderView();
    }));
  }

  async function renderView() {
    const content = $("#portal-content");
    const alert = $("#portal-alert");
    clearAlert(alert);
    content.innerHTML = '<div class="loading">Loading workspace…</div>';
    try {
      if (state.view === "dashboard") {
        $("#page-title").textContent = "Service overview";
        $("#page-subtitle").textContent = "A current view of service requests and team workload.";
        state.dashboard = await apiRequest("/api/admin/dashboard", { auth: true });
        renderDashboard(state.dashboard);
      } else if (state.view === "queue") {
        $("#page-title").textContent = "Request queue";
        $("#page-subtitle").textContent = state.role === "Administrator"
          ? "Review and support request processing across the service teams."
          : "Review requests assigned to you and take new requests when available.";
        state.queue = await apiRequest("/api/staff/requests", { auth: true });
        renderQueue(state.queue);
      } else {
        $("#page-title").textContent = "Your requests";
        $("#page-subtitle").textContent = "Submit a service request or track its progress by reference.";
        await renderStudentWorkspace();
      }
    } catch (error) {
      content.innerHTML = "";
      showAlert(alert, error.message);
      if (error.status === 401) { clearSession(); showAlert($("#login-alert"), error.message); }
    }
  }

  async function renderStudentWorkspace() {
    if (!state.categories.length) state.categories = await apiRequest("/api/categories");
    const categoryOptions = state.categories.map(category =>
      `<option value="${escapeHtml(category.id)}">${escapeHtml(category.name)}</option>`
    ).join("");
    $("#portal-content").innerHTML = `
      <div class="portal-grid">
        <section class="content-card" aria-labelledby="submit-heading">
          <p class="card-kicker">NEW REQUEST</p>
          <h2 id="submit-heading">How can we help?</h2>
          <p class="muted">Choose the service area and describe what you need. Please do not include passwords or other sensitive login details.</p>
          <form id="request-form" class="request-form">
            <label for="request-category">Service category</label>
            <select id="request-category" required><option value="">Select a category</option>${categoryOptions}</select>
            <label for="request-description">Request details</label>
            <textarea id="request-description" maxlength="5000" placeholder="Describe the issue or service you need…" required></textarea>
            <div class="char-count" id="description-count">0 / 5000</div>
            <div class="form-actions"><button class="button button-primary" type="submit" id="submit-request-button">Submit request <span aria-hidden="true">→</span></button></div>
          </form>
          <div id="submit-result" aria-live="polite"></div>
        </section>
        <section class="content-card" aria-labelledby="student-track-heading">
          <p class="card-kicker">REQUEST STATUS</p>
          <h2 id="student-track-heading">Track a request</h2>
          <p class="muted">Use the reference from your confirmation. Tracking shows status and timestamps only.</p>
          <form class="tracking-form" id="student-track-form">
            <label class="visually-hidden" for="student-reference">Request reference</label>
            <input id="student-reference" placeholder="Enter request reference" required />
            <button class="button button-outline" type="submit">Track</button>
          </form>
          <div class="tracking-result" id="student-track-result" aria-live="polite"></div>
        </section>
      </div>`;
    const description = $("#request-description");
    description.addEventListener("input", () => { $("#description-count").textContent = `${description.value.length} / 5000`; });
    $("#request-form").addEventListener("submit", submitStudentRequest);
    $("#student-track-form").addEventListener("submit", event => trackFromForm(event, "#student-reference", "#student-track-result"));
  }

  async function submitStudentRequest(event) {
    event.preventDefault();
    const button = $("#submit-request-button");
    button.disabled = true;
    $("#submit-result").replaceChildren();
    try {
      const result = await apiRequest("/api/requests", {
        method: "POST", auth: true,
        body: { categoryId: $("#request-category").value, description: $("#request-description").value.trim() }
      });
      $("#submit-result").innerHTML = `<div class="inline-success"><strong>Request submitted.</strong><br />Your reference is<br /><span class="reference-value">${escapeHtml(result.reference)}</span><br />Keep this reference to check progress.</div>`;
      $("#student-reference").value = result.reference;
      $("#request-description").value = "";
      $("#description-count").textContent = "0 / 5000";
      await trackReference(result.reference, "#student-track-result");
    } catch (error) {
      showAlert($("#portal-alert"), error.message);
    } finally { button.disabled = false; }
  }

  async function trackFromForm(event, inputSelector, resultSelector) {
    event.preventDefault();
    const reference = $(inputSelector).value.trim();
    await trackReference(reference, resultSelector);
  }

  async function trackReference(reference, resultSelector) {
    const target = $(resultSelector);
    target.innerHTML = '<div class="loading">Checking request status…</div>';
    try {
      const item = await apiRequest(`/api/requests/${encodeURIComponent(reference)}`);
      const status = statusName(item.status);
      target.innerHTML = `<div class="status-panel"><strong>${escapeHtml(item.reference)}</strong>${statusBadge(status)}<div class="status-meta"><span>Category: ${escapeHtml(item.category)}</span><span>Submitted: ${escapeHtml(formatDate(item.createdAt))}</span><span>Last updated: ${escapeHtml(formatDate(item.updatedAt))}</span></div></div>`;
    } catch (error) {
      target.innerHTML = `<div class="alert alert-error">${escapeHtml(error.status === 404 ? "No request was found for that reference. Check it and try again." : error.message)}</div>`;
    }
  }

  async function renderQueue(items) {
    const content = $("#portal-content");
    if (!items?.length) {
      content.innerHTML = `<section class="content-card empty-state"><div class="empty-state-mark" aria-hidden="true">✓</div><h3>Queue is clear</h3><p>There are no requests available in your queue right now.</p></section>`;
      return;
    }
    const rows = items.map(item => `
      <tr>
        <td><span class="request-reference">${escapeHtml(item.reference)}</span><div class="muted">${escapeHtml(formatDate(item.submittedAt))}</div></td>
        <td><span class="request-category">${escapeHtml(item.category)}</span></td>
        <td><div class="request-description">${escapeHtml(item.description)}</div></td>
        <td>${statusBadge(item.status)}</td>
        <td><div class="action-list">${actionsFor(item)}</div></td>
      </tr>`).join("");
    content.innerHTML = `<section class="content-card"><div class="form-actions" style="justify-content:space-between;margin:0 0 16px"><div><p class="card-kicker">SERVICE OPERATIONS</p><h2>${items.length} ${items.length === 1 ? "request" : "requests"}</h2></div><button class="button button-outline button-small" id="refresh-queue" type="button">Refresh queue</button></div><div class="table-wrap"><table class="data-table"><thead><tr><th>Reference / submitted</th><th>Category</th><th>Request details</th><th>Status</th><th>Available action</th></tr></thead><tbody>${rows}</tbody></table></div></section>`;
    $("#refresh-queue").addEventListener("click", renderView);
    content.querySelectorAll("[data-action]").forEach(button => button.addEventListener("click", () => handleStaffAction(button.dataset.reference, button.dataset.action)));
  }

  function actionsFor(item) {
    const status = statusName(item.status);
    const buttons = [];
    const add = (action, label, tone = "primary") => buttons.push(`<button class="button button-action ${tone}" type="button" data-reference="${escapeHtml(item.reference)}" data-action="${action}">${label}</button>`);
    if (status === "Submitted" && !item.assignedStaffId) add("assign", "Assign to me", "gold");
    if (status === "Assigned" || status === "AwaitingInformation") add("start", status === "Assigned" ? "Start" : "Resume");
    if (status === "InProgress") { add("request-information", "Request info", "gold"); add("resolve", "Resolve"); }
    if (status === "Resolved") add("close", "Close", "gold");
    return buttons.length ? buttons.join("") : '<span class="muted">No action</span>';
  }

  async function handleStaffAction(reference, action) {
    const details = {
      "request-information": { title: "Request more information", label: "Information needed from the student", help: "Describe what the student should provide." },
      resolve: { title: "Resolve request", label: "Resolution details", help: "Summarize the resolution that will be recorded." }
    }[action];
    if (details) {
      const dialog = $("#action-dialog");
      dialog.dataset.reference = reference;
      dialog.dataset.action = action;
      $("#action-title").textContent = details.title;
      $("#action-description").textContent = details.help;
      $("#action-label").textContent = details.label;
      $("#action-note").value = "";
      dialog.showModal();
      return;
    }
    await performStaffAction(reference, action);
  }

  async function performStaffAction(reference, action, note = "") {
    const pathAction = action === "assign" ? "assign" : action;
    const body = action === "request-information" ? { note } : action === "resolve" ? { resolutionDetails: note } : undefined;
    try {
      await apiRequest(`/api/staff/requests/${encodeURIComponent(reference)}/${pathAction}`, { method: "POST", auth: true, body });
      await renderView();
      showAlert($("#portal-alert"), actionSuccess(action, reference), "info");
    } catch (error) { showAlert($("#portal-alert"), error.message); }
  }

  function actionSuccess(action, reference) {
    const messages = { assign: "Request assigned to your account.", start: "Request moved to in progress.", "request-information": "Information request recorded.", resolve: "Request resolved.", close: "Request closed." };
    return `${messages[action] || "Request updated."} · ${reference}`;
  }

  function renderDashboard(data) {
    const statusCounts = Object.fromEntries((data.requestsByStatus || []).map(item => [statusName(item.status), item.requestCount]));
    const categoryCounts = data.requestsByCategory || [];
    const maxStatus = Math.max(1, ...STATUS_ORDER.map(status => statusCounts[status] || 0));
    const maxCategory = Math.max(1, ...categoryCounts.map(item => item.requestCount));
    const staff = data.requestsByAssignedStaff || [];
    const recent = data.recentRequests || [];
    const statusRows = STATUS_ORDER.map(status => `<div class="bar-row"><span>${escapeHtml(status)}</span><div class="bar-track"><div class="bar-fill" style="width:${Math.round((statusCounts[status] || 0) / maxStatus * 100)}%"></div></div><span class="bar-count">${statusCounts[status] || 0}</span></div>`).join("");
    const categoryRows = categoryCounts.map(item => `<div class="bar-row"><span>${escapeHtml(item.category)}</span><div class="bar-track"><div class="bar-fill gold" style="width:${Math.round(item.requestCount / maxCategory * 100)}%"></div></div><span class="bar-count">${item.requestCount}</span></div>`).join("");
    const staffRows = staff.length ? staff.map((item, index) => `<div class="staff-row"><span class="staff-id">Staff account ${index + 1} · ${escapeHtml(String(item.staffId).slice(0, 8))}…</span><span class="staff-total">${item.requestCount} requests</span></div>`).join("") : '<p class="muted">No requests are assigned.</p>';
    const recentRows = recent.length ? recent.map(item => `<div class="recent-item"><div><span class="request-reference">${escapeHtml(item.reference)}</span><p class="muted">${escapeHtml(item.category)} · ${escapeHtml(formatDate(item.submittedAt))}</p></div>${statusBadge(item.status)}</div>`).join("") : '<p class="muted">No requests yet.</p>';
    $("#portal-content").innerHTML = `
      <div class="stat-grid">
        <article class="stat-card"><div class="stat-label">All requests</div><div class="stat-value">${data.totalRequestCount}</div></article>
        <article class="stat-card green-accent"><div class="stat-label">Resolved / closed</div><div class="stat-value">${data.resolvedRequestCount}</div></article>
        <article class="stat-card gold-accent"><div class="stat-label">Unresolved</div><div class="stat-value">${data.unresolvedRequestCount}</div></article>
        <article class="stat-card"><div class="stat-label">Assigned workload</div><div class="stat-value">${staff.reduce((sum, item) => sum + item.requestCount, 0)}</div></article>
      </div>
      <div class="dashboard-grid">
        <section class="content-card dashboard-card"><p class="card-kicker">REQUEST LIFECYCLE</p><h2>By status</h2><div class="bar-list">${statusRows}</div></section>
        <section class="content-card dashboard-card"><p class="card-kicker">SERVICE AREAS</p><h2>By category</h2><div class="bar-list">${categoryRows}</div></section>
      </div>
      <div class="dashboard-grid">
        <section class="content-card dashboard-card"><p class="card-kicker">TEAM WORKLOAD</p><h2>Requests by assigned staff</h2><div class="staff-list">${staffRows}</div></section>
        <section class="content-card dashboard-card"><p class="card-kicker">LATEST ACTIVITY</p><h2>Recent requests</h2><div class="recent-list">${recentRows}</div></section>
      </div>`;
  }

  async function login(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const button = $("#login-submit");
    clearAlert($("#login-alert"));
    button.disabled = true;
    try {
      const result = await apiRequest("/api/auth/login", {
        method: "POST",
        body: { email: $("#login-email").value.trim(), password: $("#login-password").value }
      });
      saveTokens(result);
      state.role = await detectRole();
      form.reset();
      await enterPortal();
    } catch (error) {
      clearSession();
      showAlert($("#login-alert"), error.status === 401
        ? "We could not sign you in with those details. Check your email and password and try again."
        : error.message);
    } finally { button.disabled = false; }
  }

  async function restoreSession() {
    if (!token("accessToken")) return;
    try {
      state.role = await detectRole();
      await enterPortal();
    } catch {
      clearSession();
    }
  }

  function initializeDialog() {
    const dialog = $("#action-dialog");
    $("#action-cancel").addEventListener("click", () => dialog.close("cancel"));
    $("#action-form").addEventListener("submit", async event => {
      event.preventDefault();
      const note = $("#action-note").value.trim();
      if (!note) { $("#action-note").focus(); return; }
      const { reference, action } = dialog.dataset;
      dialog.close();
      await performStaffAction(reference, action, note);
    });
  }

  $("#login-form").addEventListener("submit", login);
  $("#logout-button").addEventListener("click", () => { clearSession(); clearAlert($("#login-alert")); window.scrollTo({ top: 0, behavior: "smooth" }); });
  $("#guest-track-form").addEventListener("submit", event => trackFromForm(event, "#guest-reference", "#guest-track-result"));
  initializeDialog();
  restoreSession();
})();
