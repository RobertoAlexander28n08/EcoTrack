const escapeHtml = value => String(value).replace(/[&<>"']/g, character => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
})[character]);

const protectedRoles = new Set(["Admin", "Vecino", "Reciclador"]);

function permissionInputs(permissions, selected = [], disabled = false) {
  const selectedPermissions = new Set(selected);
  return permissions.map(permission => `
    <label class="permission-option">
      <input type="checkbox" name="permissions" value="${escapeHtml(permission)}" ${selectedPermissions.has(permission) ? "checked" : ""} ${disabled ? "disabled" : ""}>
      <span>${escapeHtml(permission)}</span>
    </label>`).join("");
}

function selectedValues(select) {
  return [...select.selectedOptions].map(option => option.value);
}

export function setupAdminPanel({ api, hasPermission, notify }) {
  const panel = document.getElementById("panel-admin");
  const usersSection = document.getElementById("admin-users-section");
  const rolesSection = document.getElementById("admin-roles-section");
  const collectionRulesSection = document.getElementById("collection-rules-section");
  const ecoPointRulesSection = document.getElementById("eco-point-rules-section");
  const materialReportSection = document.getElementById("material-report-section");

  document.getElementById("create-user-form").addEventListener("submit", async event => {
    event.preventDefault();
    const form = event.currentTarget;
    const values = new FormData(form);
    try {
      await api("/users", {
        method: "POST",
        body: JSON.stringify({
          displayName: values.get("displayName"),
          email: values.get("email"),
          password: values.get("password"),
          role: values.get("role")
        })
      });
      form.reset();
      notify("Usuario creado.");
      await refresh();
    } catch (error) { notify(error.message); }
  });

  document.getElementById("create-role-form").addEventListener("submit", async event => {
    event.preventDefault();
    const form = event.currentTarget;
    const values = new FormData(form);
    try {
      await api("/roles", {
        method: "POST",
        body: JSON.stringify({ name: values.get("name"), permissions: values.getAll("permissions") })
      });
      form.reset();
      notify("Rol creado.");
      await refresh();
    } catch (error) { notify(error.message); }
  });

  document.getElementById("create-collection-rule-form").addEventListener("submit", async event => {
    event.preventDefault();
    const form = event.currentTarget;
    const values = new FormData(form);
    try {
      await api("/collection-rules", {
        method: "POST",
        body: JSON.stringify({
          material: values.get("material"),
          minimumQuantityKg: Number(values.get("minimumQuantityKg")),
          maximumQuantityKg: Number(values.get("maximumQuantityKg")),
          preparationInstructions: values.get("preparationInstructions")
        })
      });
      form.reset();
      notify("Regla de recolección agregada.");
      await refresh();
    } catch (error) { notify(error.message); }
  });

  panel.addEventListener("click", async event => {
    const button = event.target.closest("button[data-action]");
    if (!button) return;
    const card = button.closest("[data-entity-id]");
    if (!card) return;
    const { action } = button.dataset;
    const { entityId } = card.dataset;

    try {
      if (action === "save-profile") {
        await api(`/users/${encodeURIComponent(entityId)}`, {
          method: "PUT",
          body: JSON.stringify({
            displayName: card.querySelector("[name=displayName]").value,
            email: card.querySelector("[name=email]").value
          })
        });
        notify("Datos del usuario actualizados.");
      } else if (action === "save-user-roles") {
        await api(`/users/${encodeURIComponent(entityId)}/roles`, {
          method: "PUT",
          body: JSON.stringify({ roles: selectedValues(card.querySelector("[name=roles]")) })
        });
        notify("Roles del usuario actualizados. Para reflejar permisos nuevos, debe iniciar sesión otra vez.");
      } else if (action === "delete-user") {
        if (!window.confirm("¿Eliminar este usuario? Esta acción no se puede deshacer.")) return;
        await api(`/users/${encodeURIComponent(entityId)}`, { method: "DELETE" });
        notify("Usuario eliminado.");
      } else if (action === "save-role-name") {
        await api(`/roles/${encodeURIComponent(entityId)}`, {
          method: "PUT",
          body: JSON.stringify({ name: card.querySelector("[name=roleName]").value })
        });
        notify("Nombre del rol actualizado.");
      } else if (action === "save-role-permissions") {
        const permissions = [...card.querySelectorAll("[name=permissions]:checked")].map(input => input.value);
        await api(`/roles/${encodeURIComponent(entityId)}/permissions`, {
          method: "PUT",
          body: JSON.stringify({ permissions })
        });
        notify("Permisos del rol actualizados.");
      } else if (action === "delete-role") {
        if (!window.confirm("¿Eliminar este rol? Solo se puede borrar si no está asignado a usuarios.")) return;
        await api(`/roles/${encodeURIComponent(entityId)}`, { method: "DELETE" });
        notify("Rol eliminado.");
      } else if (action === "save-collection-rule") {
        await api(`/collection-rules/${encodeURIComponent(entityId)}`, {
          method: "PUT",
          body: JSON.stringify({
            material: card.querySelector("[name=material]").value,
            minimumQuantityKg: Number(card.querySelector("[name=minimumQuantityKg]").value),
            maximumQuantityKg: Number(card.querySelector("[name=maximumQuantityKg]").value),
            preparationInstructions: card.querySelector("[name=preparationInstructions]").value,
            isActive: card.querySelector("[name=isActive]").checked
          })
        });
        notify("Regla de recolección actualizada.");
      } else if (action === "save-eco-point-rule") {
        const threshold = card.querySelector("[name=bonusThresholdKg]").value.trim();
        await api(`/eco-point-rules/${encodeURIComponent(entityId)}`, {
          method: "PUT",
          body: JSON.stringify({
            pointsPerKg: Number(card.querySelector("[name=pointsPerKg]").value),
            bonusThresholdKg: threshold ? Number(threshold) : null,
            bonusPoints: Number(card.querySelector("[name=bonusPoints]").value),
            isActive: card.querySelector("[name=isActive]").checked
          })
        });
        notify("Regla de puntos ecológicos actualizada.");
      }
      await refresh();
    } catch (error) { notify(error.message); }
  });

  async function refresh() {
    usersSection.hidden = !hasPermission("users.read");
    rolesSection.hidden = !hasPermission("roles.read");
    collectionRulesSection.hidden = !hasPermission("collection-rules.manage");
    ecoPointRulesSection.hidden = !hasPermission("collection-rules.manage");
    materialReportSection.hidden = !hasPermission("collection-rules.manage");
    if (panel.hidden) return;

    const [users, roles, catalog, collectionRules, ecoPointRules, materialReport] = await Promise.all([
      hasPermission("users.read") ? api("/users") : Promise.resolve([]),
      hasPermission("roles.read") ? api("/roles") : Promise.resolve([]),
      hasPermission("roles.read") ? api("/roles/permissions") : Promise.resolve({ permissions: [] }),
      hasPermission("collection-rules.manage") ? api("/collection-rules/manage") : Promise.resolve([]),
      hasPermission("collection-rules.manage") ? api("/eco-point-rules/manage") : Promise.resolve([]),
      hasPermission("collection-rules.manage") ? api("/reports/collections-by-material") : Promise.resolve([])
    ]);
    const permissions = catalog.permissions ?? [];

    const matrix = document.getElementById("permission-matrix");
    matrix.innerHTML = roles.length && permissions.length ? `
      <table class="permission-matrix-table">
        <caption>Permisos efectivos asignados actualmente a cada rol</caption>
        <thead><tr><th scope="col">Permiso</th>${roles.map(role => `<th scope="col">${escapeHtml(role.name)}</th>`).join("")}</tr></thead>
        <tbody>${permissions.map(permission => `<tr>
          <th scope="row">${escapeHtml(permission)}</th>
          ${roles.map(role => {
            const allowed = role.permissions.includes(permission);
            return `<td><span class="matrix-mark ${allowed ? "allowed" : "denied"}" aria-label="${allowed ? "Permitido" : "No permitido"}">${allowed ? "✓" : "—"}</span></td>`;
          }).join("")}
        </tr>`).join("")}</tbody>
      </table>` : '<div class="empty-state">No hay datos de permisos para mostrar.</div>';

    document.getElementById("collection-rule-list").innerHTML = collectionRules.length ? `
      <table class="collection-rules-table">
        <caption>Reglas aplicadas a las nuevas solicitudes</caption>
        <thead><tr><th scope="col">Material</th><th scope="col">Mínimo (kg)</th><th scope="col">Máximo (kg)</th><th scope="col">Instrucciones</th><th scope="col">Activa</th><th scope="col">Acción</th></tr></thead>
        <tbody>${collectionRules.map(rule => `
          <tr data-entity-id="${escapeHtml(rule.id)}">
            <td><input aria-label="Material" name="material" value="${escapeHtml(rule.material)}" minlength="2" maxlength="40" required></td>
            <td><input aria-label="Cantidad mínima en kg" name="minimumQuantityKg" type="number" min="0.1" max="1000" step="0.1" value="${escapeHtml(rule.minimumQuantityKg)}" required></td>
            <td><input aria-label="Cantidad máxima en kg" name="maximumQuantityKg" type="number" min="0.1" max="1000" step="0.1" value="${escapeHtml(rule.maximumQuantityKg)}" required></td>
            <td><input aria-label="Instrucciones de preparación" name="preparationInstructions" value="${escapeHtml(rule.preparationInstructions)}" maxlength="240"></td>
            <td><input aria-label="Regla activa" name="isActive" type="checkbox" ${rule.isActive ? "checked" : ""}></td>
            <td><button class="button secondary" type="button" data-action="save-collection-rule">Guardar</button></td>
          </tr>`).join("")}</tbody>
      </table>` : '<div class="empty-state">No hay reglas configuradas.</div>';

    document.getElementById("eco-point-rule-list").innerHTML = ecoPointRules.length ? `
      <table class="eco-point-rules-table">
        <caption>Puntos que se acreditarán al completar una solicitud</caption>
        <thead><tr><th scope="col">Material</th><th scope="col">Puntos/kg</th><th scope="col">Bono desde (kg)</th><th scope="col">Puntos de bono</th><th scope="col">Activa</th><th scope="col">Acción</th></tr></thead>
        <tbody>${ecoPointRules.map(rule => `
          <tr data-entity-id="${escapeHtml(rule.id)}">
            <th scope="row">${escapeHtml(rule.material)}</th>
            <td><input aria-label="Puntos por kg para ${escapeHtml(rule.material)}" name="pointsPerKg" type="number" min="0" max="1000" step="0.01" value="${escapeHtml(rule.pointsPerKg)}" required></td>
            <td><input aria-label="Umbral del bono para ${escapeHtml(rule.material)}" name="bonusThresholdKg" type="number" min="0.1" max="1000" step="0.1" value="${rule.bonusThresholdKg == null ? "" : escapeHtml(rule.bonusThresholdKg)}"></td>
            <td><input aria-label="Puntos de bono para ${escapeHtml(rule.material)}" name="bonusPoints" type="number" min="0" max="100000" step="1" value="${escapeHtml(rule.bonusPoints)}" required></td>
            <td><input aria-label="Regla de puntos activa para ${escapeHtml(rule.material)}" name="isActive" type="checkbox" ${rule.isActive ? "checked" : ""}></td>
            <td><button class="button secondary" type="button" data-action="save-eco-point-rule">Guardar</button></td>
          </tr>`).join("")}</tbody>
      </table>` : '<div class="empty-state">No hay reglas de puntos ecológicos.</div>';

    const formatReportNumber = value => Number(value).toLocaleString("es-EC", { maximumFractionDigits: 2 });
    document.getElementById("material-report-list").innerHTML = materialReport.length ? `
      <table class="collection-rules-table">
        <caption>Solicitudes completadas, agrupadas por material</caption>
        <thead><tr><th scope="col">Material</th><th scope="col">Rango (kg)</th><th scope="col">Regla de puntos</th><th scope="col">Solicitudes</th><th scope="col">Kg recogidos</th><th scope="col">Puntos acreditados</th></tr></thead>
        <tbody>${materialReport.map(row => {
          const bonus = row.bonusThresholdKg == null
            ? ""
            : ` + ${formatReportNumber(row.bonusPoints)} desde ${formatReportNumber(row.bonusThresholdKg)} kg`;
          return `<tr>
            <th scope="row">${escapeHtml(row.material)}</th>
            <td>${formatReportNumber(row.minimumQuantityKg)}–${formatReportNumber(row.maximumQuantityKg)}${row.isActive ? "" : " (inactiva)"}</td>
            <td>${formatReportNumber(row.pointsPerKg)} puntos/kg${bonus}</td>
            <td>${formatReportNumber(row.completedRequestCount)}</td>
            <td>${formatReportNumber(row.totalQuantityKg)}</td>
            <td>${formatReportNumber(row.totalEcoPoints)}</td>
          </tr>`;
        }).join("")}</tbody>
      </table>` : '<div class="empty-state">No hay materiales configurados para el reporte.</div>';

    const roleChoices = roles.length ? roles : [{ name: "Vecino" }, { name: "Reciclador" }];
    const createRoleSelect = document.getElementById("new-user-role");
    createRoleSelect.innerHTML = roleChoices.map(role => `<option value="${escapeHtml(role.name)}">${escapeHtml(role.name)}</option>`).join("");

    document.getElementById("user-list").innerHTML = users.length ? users.map(user => `
      <article class="admin-card" data-entity-id="${escapeHtml(user.id)}">
        <div class="admin-fields">
          <label>Nombre<input name="displayName" value="${escapeHtml(user.displayName)}" maxlength="100" ${hasPermission("users.update") ? "" : "readonly"}></label>
          <label>Correo<input name="email" type="email" value="${escapeHtml(user.email)}" ${hasPermission("users.update") ? "" : "readonly"}></label>
          ${hasPermission("users.update") && hasPermission("roles.read") ? `<label>Roles<select name="roles" multiple>${roles.map(role => `<option value="${escapeHtml(role.name)}" ${user.roles.includes(role.name) ? "selected" : ""}>${escapeHtml(role.name)}</option>`).join("")}</select><small>Usa Ctrl o Cmd para seleccionar varios.</small></label>` : `<p class="admin-meta">Roles: ${escapeHtml(user.roles.join(", "))}</p>`}
        </div>
        <div class="admin-actions">
          ${hasPermission("users.update") ? `<button class="button secondary" type="button" data-action="save-profile">Guardar datos</button>` : ""}
          ${hasPermission("users.update") && hasPermission("roles.read") ? `<button class="button secondary" type="button" data-action="save-user-roles">Guardar roles</button>` : ""}
          ${hasPermission("users.delete") ? `<button class="button danger" type="button" data-action="delete-user">Eliminar</button>` : ""}
        </div>
      </article>`).join("") : '<div class="empty-state">No hay usuarios registrados.</div>';

    document.getElementById("role-permission-options").innerHTML = permissionInputs(permissions);
    document.getElementById("role-list").innerHTML = roles.length ? roles.map(role => {
      const isBuiltIn = protectedRoles.has(role.name);
      const canEditPermissions = hasPermission("roles.permissions.manage") && !isBuiltIn;
      return `<article class="admin-card" data-entity-id="${escapeHtml(role.id)}">
        <div class="admin-fields">
          <label>Nombre del rol<input name="roleName" value="${escapeHtml(role.name)}" maxlength="32" ${!hasPermission("roles.update") || isBuiltIn ? "readonly" : ""}></label>
          <p class="admin-meta">Usuarios asignados: ${role.assignedUsers}</p>
        </div>
        <div class="permission-grid">${permissionInputs(permissions, role.permissions, !canEditPermissions)}</div>
        <div class="admin-actions">
          ${hasPermission("roles.update") && !isBuiltIn ? `<button class="button secondary" type="button" data-action="save-role-name">Guardar nombre</button>` : ""}
          ${canEditPermissions ? `<button class="button secondary" type="button" data-action="save-role-permissions">Guardar permisos</button>` : ""}
          ${hasPermission("roles.delete") && !isBuiltIn ? `<button class="button danger" type="button" data-action="delete-role">Eliminar rol</button>` : ""}
        </div>
      </article>`;
    }).join("") : '<div class="empty-state">No hay roles disponibles.</div>';

    document.getElementById("create-user-section").hidden = !hasPermission("users.create");
    document.getElementById("create-role-section").hidden = !hasPermission("roles.create");
  }

  return { refresh };
}
