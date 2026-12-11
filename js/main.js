import { api, signIn, signOut } from "./api.js";
import { setupAdminPanel } from "./admin.js";
import { isInsideQuitoBounds, validateNewRequest } from "./core.js";

let currentUser = null;
let route = null;
let toastTimer;
let routeMap = null;
let routeMapLayer = null;
let requestMap = null;
let requestLocationMarker = null;
let collectionRules = [];
let reloadCollectionRules = async () => {};
const routeMapMarkers = new Map();
const QUITO_MAP_BOUNDS = [[-0.45, -78.65], [-0.04, -78.30]];

const DEMO_ROUTE_STOPS = Object.freeze({
  "Punto de reciclaje comunitario": Object.freeze({ order: 1, coordinates: [-0.2082, -78.4953] }),
  "Familia Rivera": Object.freeze({ order: 2, coordinates: [-0.2016, -78.4939] }),
  "Centro vecinal": Object.freeze({ order: 3, coordinates: [-0.1807, -78.4808] })
});

const escapeHtml = value => String(value).replace(/[&<>"']/g, character => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
})[character]);
const hasPermission = permission => currentUser?.permissions.includes(permission) ?? false;

function notify(message) {
  const toast = document.getElementById("toast");
  toast.textContent = message;
  toast.hidden = false;
  window.clearTimeout(toastTimer);
  toastTimer = window.setTimeout(() => { toast.hidden = true; }, 4000);
}

function renderRequests(requests) {
  const list = document.getElementById("request-list");
  if (!requests.length) {
    list.innerHTML = '<div class="empty-state">Todavía no hay solicitudes registradas.</div>';
    return;
  }
  list.innerHTML = requests.map(request => {
    const statusClass = request.status === "Completada" ? "ready" : request.status === "En camino" ? "progress" : "";
    const createdAt = new Date(request.createdAtUtc).toLocaleString("es", { dateStyle: "medium", timeStyle: "short" });
    const canUpdate = hasPermission("requests.status.update");
    const nextStatus = request.status === "Programada" ? "En camino" : request.status === "En camino" ? "Completada" : null;
    const latitude = request.latitude == null ? null : Number(request.latitude);
    const longitude = request.longitude == null ? null : Number(request.longitude);
    const locationLink = Number.isFinite(latitude) && Number.isFinite(longitude)
      ? `<div class="request-meta"><a href="https://www.openstreetmap.org/?mlat=${latitude.toFixed(6)}&mlon=${longitude.toFixed(6)}#map=17/${latitude.toFixed(6)}/${longitude.toFixed(6)}" target="_blank" rel="noopener noreferrer">Ver ubicación (${latitude.toFixed(5)}, ${longitude.toFixed(5)})</a></div>`
      : "";
    const address = request.address ? ` · ${escapeHtml(request.address)}` : "";
    const awardedPoints = request.status === "Completada"
      ? `<div class="request-meta request-points">${escapeHtml(Number(request.ecoPointsAwarded ?? 0).toLocaleString("es"))} puntos ecológicos acreditados</div>`
      : "";
    return `<article class="request">
      <div class="request-main">
        <div class="request-title">${escapeHtml(request.material)} · ${escapeHtml(request.quantity)} kg</div>
        <div class="request-meta">${escapeHtml(request.id)}${address} · ${escapeHtml(createdAt)}</div>
        ${locationLink}
        ${request.description ? `<div class="request-meta">${escapeHtml(request.description)}</div>` : ""}
        ${awardedPoints}
      </div>
      <div class="admin-actions">
        <span class="badge ${statusClass}">${escapeHtml(request.status)}</span>
        ${canUpdate && nextStatus ? `<button class="button secondary" data-request-id="${escapeHtml(request.id)}" data-next-status="${escapeHtml(nextStatus)}" type="button">${nextStatus === "En camino" ? "Marcar en camino" : "Completar"}</button>` : ""}
        ${hasPermission("requests.delete") ? `<button class="button danger" data-delete-request-id="${escapeHtml(request.id)}" type="button">Eliminar</button>` : ""}
      </div>
    </article>`;
  }).join("");
}

async function refreshRequests() {
  const list = document.getElementById("request-list");
  list.innerHTML = '<div class="empty-state">Cargando solicitudes…</div>';
  const balanceCard = document.getElementById("points-balance-card");
  const showPersonalBalance = !hasPermission("requests.read.all");
  balanceCard.hidden = !showPersonalBalance;
  try {
    const [requests, balance] = await Promise.all([
      api("/requests"),
      showPersonalBalance ? api("/requests/points/balance") : Promise.resolve(null)
    ]);
    if (balance) document.getElementById("points-balance").textContent = Number(balance.balance).toLocaleString("es");
    renderRequests(requests);
  } catch (error) {
    list.innerHTML = `<div class="empty-state">${escapeHtml(error.message)}</div>`;
    if (showPersonalBalance) document.getElementById("points-balance").textContent = "—";
  }
}

function renderRouteMap(stops) {
  const section = document.getElementById("route-map-section");
  const mapElement = document.getElementById("route-map");
  const message = document.getElementById("route-map-message");
  section.hidden = false;

  if (!window.L) {
    message.textContent = "No se pudo cargar Leaflet. Revisa la conexión a Internet y vuelve a abrir la ruta.";
    return;
  }

  if (!routeMap) {
    routeMap = window.L.map(mapElement, { scrollWheelZoom: false });
    const tiles = window.L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
      maxZoom: 19,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    });
    tiles.on("tileerror", () => {
      message.textContent = "No se pudieron cargar los mosaicos del mapa. Revisa tu conexión a Internet.";
    });
    tiles.addTo(routeMap);
  }

  if (routeMapLayer) {
    routeMap.removeLayer(routeMapLayer);
    routeMapLayer = null;
  }
  routeMapMarkers.clear();

  const locatedStops = stops
    .map(stop => ({ stop, location: DEMO_ROUTE_STOPS[stop.name] }))
    .filter(item => item.location)
    .sort((left, right) => left.location.order - right.location.order);

  if (!locatedStops.length) {
    message.textContent = "Esta ruta no tiene paradas con coordenadas de demostración.";
    return;
  }

  const markers = locatedStops.map(({ stop, location }) => {
    const marker = window.L.marker(location.coordinates, {
      title: stop.name,
      alt: `Parada ${location.order}: ${stop.name}`,
      icon: window.L.divIcon({
        className: "route-map-div-icon",
        html: `<span class="route-map-marker${stop.done ? " is-done" : ""}">${location.order}</span>`,
        iconSize: [32, 32],
        iconAnchor: [16, 16]
      })
    });
    marker.bindPopup(
      `<strong>${escapeHtml(stop.name)}</strong><br>${escapeHtml(stop.address)}<br>${stop.done ? "Parada registrada" : "Pendiente"}`
    );
    routeMapMarkers.set(stop.id, marker);
    return marker;
  });

  routeMapLayer = window.L.featureGroup(markers).addTo(routeMap);

  const missingLocations = stops.length - locatedStops.length;
  message.textContent = `Puntos aproximados de demostración en Quito; no representan domicilios reales. El mapa base requiere conexión a Internet.${missingLocations ? ` ${missingLocations} parada(s) no tienen coordenadas de demostración.` : ""}`;

  routeMap.invalidateSize();
  window.requestAnimationFrame(() => {
    if (locatedStops.length === 1) {
      routeMap.setView(locatedStops[0].location.coordinates, 15);
    } else {
      routeMap.fitBounds(routeMapLayer.getBounds().pad(0.18), { maxZoom: 14 });
    }
  });
}

function renderRoutes(routes) {
  const list = document.getElementById("stop-list");
  if (!routes.length) {
    route = null;
    document.getElementById("route-map-section").hidden = true;
    if (routeMapLayer) {
      routeMap.removeLayer(routeMapLayer);
      routeMapLayer = null;
    }
    routeMapMarkers.clear();
    list.innerHTML = '<li class="empty-state">No hay rutas asignadas.</li>';
    document.getElementById("route-actions").replaceChildren();
    document.getElementById("stops-count").textContent = "0/0";
    document.getElementById("route-state").textContent = "Sin ruta";
    document.getElementById("route-status").textContent = "Sin ruta asignada";
    return;
  }
  route = routes[0];
  const completed = route.stops.filter(stop => stop.done).length;
  const orderedStops = [...route.stops].sort((left, right) => {
    const leftOrder = DEMO_ROUTE_STOPS[left.name]?.order ?? Number.MAX_SAFE_INTEGER;
    const rightOrder = DEMO_ROUTE_STOPS[right.name]?.order ?? Number.MAX_SAFE_INTEGER;
    return leftOrder - rightOrder || left.name.localeCompare(right.name, "es");
  });
  document.getElementById("stops-count").textContent = `${completed}/${route.stops.length}`;
  document.getElementById("route-state").textContent = route.finished ? "Finalizada" : route.started ? "En curso" : "Pendiente";
  const badge = document.getElementById("route-status");
  badge.textContent = route.finished ? "Ruta finalizada" : route.started ? "Recorrido en curso" : "Lista para iniciar";
  badge.className = `badge ${route.finished || !route.started ? "ready" : "progress"}`;
  list.innerHTML = orderedStops.map((stop, index) => `
    <li class="stop ${stop.done ? "done" : ""}">
      <span class="stop-number">${stop.done ? "✓" : index + 1}</span>
      <span class="stop-info"><strong>${escapeHtml(stop.name)}</strong><small>${escapeHtml(stop.address)}</small></span>
      ${DEMO_ROUTE_STOPS[stop.name] ? `<button class="button secondary map-focus-button" type="button" data-map-stop-id="${escapeHtml(stop.id)}" aria-label="Mostrar ${escapeHtml(stop.name)} en el mapa">Ver en mapa</button>` : ""}
      ${hasPermission("routes.manage") && route.started && !route.finished && !stop.done ? `<button class="button secondary" type="button" data-stop-id="${escapeHtml(stop.id)}">Registrar</button>` : ""}
      ${stop.done ? '<span class="badge ready">Recogido</span>' : ""}
    </li>`).join("");
  renderRouteMap(orderedStops);

  const actions = document.getElementById("route-actions");
  if (!hasPermission("routes.manage") || route.finished) {
    actions.replaceChildren();
  } else if (!route.started) {
    actions.innerHTML = '<button class="button" id="start-route" type="button">Iniciar recorrido</button>';
  } else if (completed === route.stops.length) {
    actions.innerHTML = '<button class="button" id="finish-route" type="button">Finalizar recorrido</button>';
  } else {
    actions.innerHTML = '<span class="note">Registra todas las paradas para poder finalizar.</span>';
  }
}

function updateRequestLocation(point) {
  if (!isInsideQuitoBounds(point.lat, point.lng)) {
    notify("Selecciona un punto dentro del área aproximada de Quito.");
    return;
  }

  const latitude = Number(point.lat.toFixed(6));
  const longitude = Number(point.lng.toFixed(6));
  document.getElementById("latitude").value = String(latitude);
  document.getElementById("longitude").value = String(longitude);
  document.getElementById("request-location-status").textContent =
    `Punto seleccionado: ${latitude.toFixed(6)}, ${longitude.toFixed(6)}.`;

  if (requestLocationMarker) {
    requestLocationMarker.setLatLng([latitude, longitude]);
  } else {
    requestLocationMarker = window.L.marker([latitude, longitude]).addTo(requestMap);
  }
}

function initializeRequestMap() {
  const mapElement = document.getElementById("request-location-map");
  const status = document.getElementById("request-location-status");
  if (!window.L) {
    status.textContent = "No se pudo cargar Leaflet. Revisa la conexión a Internet.";
    return;
  }

  if (!requestMap) {
    requestMap = window.L.map(mapElement, { scrollWheelZoom: false, maxBoundsViscosity: 1 })
      .setView([-0.2082, -78.4953], 12);
    requestMap.setMaxBounds(QUITO_MAP_BOUNDS);
    const tiles = window.L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
      maxZoom: 19,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    });
    tiles.on("tileerror", () => {
      status.textContent = "No se pudieron cargar los mosaicos. Revisa tu conexión a Internet.";
    });
    tiles.addTo(requestMap);
    requestMap.on("click", event => updateRequestLocation(event.latlng));
  }

  window.requestAnimationFrame(() => requestMap.invalidateSize());
}

async function refreshRoutes() {
  const list = document.getElementById("stop-list");
  list.innerHTML = '<li class="empty-state">Cargando rutas…</li>';
  try {
    renderRoutes(await api("/routes"));
  } catch (error) {
    list.innerHTML = `<li class="empty-state">${escapeHtml(error.message)}</li>`;
  }
}

const adminPanel = setupAdminPanel({ api, hasPermission, notify });

function switchTab(tab) {
  if (!tab || tab.hidden) return;
  document.querySelectorAll('#app-tabs [role="tab"]').forEach(item => {
    const selected = item === tab;
    item.setAttribute("aria-selected", String(selected));
    item.tabIndex = selected ? 0 : -1;
    document.getElementById(item.getAttribute("aria-controls")).hidden = !selected;
  });
  if (tab.id === "tab-track") void refreshRequests();
  if (tab.id === "tab-new") {
    initializeRequestMap();
    void reloadCollectionRules().catch(error => notify(error.message));
  }
  if (tab.id === "tab-route") void refreshRoutes();
  if (tab.id === "tab-admin") void adminPanel.refresh().catch(error => notify(error.message));
}

function setupTabs() {
  const tabs = [...document.querySelectorAll('#app-tabs [role="tab"]')];
  tabs.forEach(tab => tab.addEventListener("click", () => switchTab(tab)));
  tabs.forEach(tab => tab.addEventListener("keydown", event => {
    if (!["ArrowLeft", "ArrowRight"].includes(event.key)) return;
    event.preventDefault();
    const visibleTabs = tabs.filter(item => !item.hidden);
    const index = visibleTabs.indexOf(tab);
    const direction = event.key === "ArrowRight" ? 1 : -1;
    const next = visibleTabs[(index + direction + visibleTabs.length) % visibleTabs.length];
    next.focus();
    switchTab(next);
  }));
}

function showAuthorizedApp(user) {
  currentUser = { ...user, permissions: [...new Set(user.permissions ?? [])] };
  document.getElementById("login-panel").hidden = true;
  document.getElementById("app-content").hidden = false;
  document.getElementById("session-user").textContent = `${user.displayName} · ${user.roles.join(", ")}`;
  document.querySelectorAll("#app-tabs [data-permission]").forEach(tab => {
    tab.hidden = !tab.dataset.permission.split("|").some(hasPermission);
  });
  for (const id of ["panel-new", "panel-track", "panel-route", "panel-admin"]) {
    document.getElementById(id).hidden = true;
  }
  const firstAllowedTab = [...document.querySelectorAll('#app-tabs [role="tab"]')].find(tab => !tab.hidden);
  if (firstAllowedTab) switchTab(firstAllowedTab);
  document.getElementById("request-scope").textContent = hasPermission("requests.read.all")
    ? "Mostrando solicitudes de toda la comunidad."
    : "Mostrando solo tus solicitudes.";
}

function clearSession() {
  signOut();
  currentUser = null;
  route = null;
  document.getElementById("app-content").hidden = true;
  document.getElementById("login-panel").hidden = false;
  document.getElementById("login-password").value = "";
  document.getElementById("login-email").focus();
}

function setupLogin() {
  document.getElementById("login-form").addEventListener("submit", async event => {
    event.preventDefault();
    const form = event.currentTarget;
    if (!form.reportValidity()) return;
    const submit = form.querySelector("button[type=submit]");
    submit.disabled = true;
    submit.textContent = "Ingresando…";
    const values = new FormData(form);
    try {
      const result = await signIn(String(values.get("email")).trim(), String(values.get("password")));
      form.reset();
      showAuthorizedApp(result.user);
      notify("Sesión iniciada correctamente.");
    } catch (error) {
      notify(error.message);
    } finally {
      submit.disabled = false;
      submit.textContent = "Iniciar sesión";
    }
  });
  document.getElementById("logout-button").addEventListener("click", clearSession);
}

function setupRequestForm() {
  const form = document.getElementById("request-form");
  const materialSelect = document.getElementById("material");
  const quantityInput = document.getElementById("quantity");
  const ruleInfo = document.getElementById("material-rule-info");
  const updateMaterialGuidance = () => {
    const rule = collectionRules.find(item => item.isActive && item.material === materialSelect.value);
    quantityInput.min = rule ? String(rule.minimumQuantityKg) : "0.1";
    quantityInput.max = rule ? String(rule.maximumQuantityKg) : "1000";
    ruleInfo.textContent = rule
      ? `${rule.minimumQuantityKg}–${rule.maximumQuantityKg} kg. ${rule.preparationInstructions || "Sin instrucciones adicionales."}`
      : "Selecciona un material para consultar sus límites e instrucciones.";
  };
  materialSelect.addEventListener("change", updateMaterialGuidance);

  async function refreshCollectionRules() {
    const previousMaterial = materialSelect.value;
    materialSelect.disabled = true;
    try {
      collectionRules = await api("/collection-rules");
      materialSelect.innerHTML = `<option value="">Selecciona un material</option>${collectionRules
        .map(rule => `<option value="${escapeHtml(rule.material)}">${escapeHtml(rule.material)}</option>`)
        .join("")}`;
      if (collectionRules.some(rule => rule.material === previousMaterial))
        materialSelect.value = previousMaterial;
      updateMaterialGuidance();
    } finally {
      materialSelect.disabled = false;
    }
  }
  reloadCollectionRules = refreshCollectionRules;

  form.addEventListener("reset", () => {
    requestLocationMarker?.remove();
    requestLocationMarker = null;
    document.getElementById("latitude").value = "";
    document.getElementById("longitude").value = "";
    document.getElementById("request-location-status").textContent =
      "Haz clic en el mapa para seleccionar el punto. El marcador representa las coordenadas elegidas; no se obtiene automáticamente el nombre de la calle.";
    updateMaterialGuidance();
  });
  form.addEventListener("submit", async event => {
    event.preventDefault();
    const form = event.currentTarget;
    if (!form.reportValidity()) return;
    const values = Object.fromEntries(new FormData(form));
    const validationErrors = validateNewRequest(values, collectionRules);
    if (Object.keys(validationErrors).length) {
      notify(Object.values(validationErrors)[0]);
      return;
    }
    try {
      const request = await api("/requests", { method: "POST", body: JSON.stringify({
        material: values.material,
        quantity: Number(values.quantity),
        address: values.address.trim() || null,
        description: values.description.trim() || null,
        latitude: Number(values.latitude),
        longitude: Number(values.longitude)
      }) });
      form.reset();
      notify(`Solicitud ${request.id} creada.`);
      switchTab(document.getElementById("tab-track"));
    } catch (error) { notify(error.message); }
  });

  document.getElementById("request-list").addEventListener("click", async event => {
    const deleteButton = event.target.closest("[data-delete-request-id]");
    if (deleteButton) {
      if (!window.confirm("¿Eliminar esta solicitud? Esta acción no se puede deshacer.")) return;
      try {
        await api(`/requests/${encodeURIComponent(deleteButton.dataset.deleteRequestId)}`, { method: "DELETE" });
        notify("Solicitud eliminada.");
        await refreshRequests();
      } catch (error) { notify(error.message); }
      return;
    }
    const button = event.target.closest("[data-request-id]");
    if (!button) return;
    try {
      await api(`/requests/${encodeURIComponent(button.dataset.requestId)}/status`, {
        method: "PUT", body: JSON.stringify({ status: button.dataset.nextStatus })
      });
      notify("Estado de la solicitud actualizado.");
      await refreshRequests();
    } catch (error) { notify(error.message); }
  });
}

function setupRouteActions() {
  document.getElementById("panel-route").addEventListener("click", async event => {
    const mapButton = event.target.closest("[data-map-stop-id]");
    if (mapButton) {
      const marker = routeMapMarkers.get(mapButton.dataset.mapStopId);
      if (!routeMap || !marker) {
        notify("No se pudo mostrar esa parada en el mapa.");
        return;
      }
      routeMap.setView(marker.getLatLng(), Math.max(routeMap.getZoom(), 15));
      marker.openPopup();
      return;
    }

    const button = event.target.closest("button");
    if (!button || !route) return;
    button.disabled = true;
    try {
      if (button.id === "start-route") {
        await api(`/routes/${route.id}/start`, { method: "POST" });
        notify("Recorrido iniciado.");
      } else if (button.id === "finish-route") {
        await api(`/routes/${route.id}/finish`, { method: "POST" });
        notify("Ruta finalizada.");
      } else if (button.dataset.stopId) {
        await api(`/routes/${route.id}/stops/${button.dataset.stopId}/complete`, { method: "POST" });
        notify("Parada registrada.");
      } else return;
      await refreshRoutes();
    } catch (error) {
      notify(error.message);
      button.disabled = false;
    }
  });
}

document.getElementById("refresh-admin").addEventListener("click", () =>
  adminPanel.refresh().catch(error => notify(error.message)));
window.addEventListener("ecotrack:unauthorized", clearSession);
setupTabs();
setupLogin();
setupRequestForm();
setupRouteActions();
