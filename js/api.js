const API_BASE_URL = window.ECOTRACK_API_URL ?? "http://localhost:5080/api";
let accessToken = null;

export class ApiError extends Error {
  constructor(message, status = 0) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

export async function api(path, options = {}) {
  const headers = new Headers(options.headers ?? {});
  if (options.body !== undefined) headers.set("Content-Type", "application/json");
  if (accessToken) headers.set("Authorization", `Bearer ${accessToken}`);

  let response;
  try {
    response = await fetch(`${API_BASE_URL}${path}`, { ...options, headers });
  } catch {
    throw new ApiError("No se pudo conectar con EcoTrack API. Inicia el backend e inténtalo otra vez.");
  }

  if (response.status === 204) return null;
  const contentType = response.headers.get("content-type") ?? "";
  const payload = contentType.includes("application/json") ? await response.json() : null;
  if (!response.ok) {
    if (response.status === 401) {
      accessToken = null;
      window.dispatchEvent(new Event("ecotrack:unauthorized"));
    }
    throw new ApiError(payload?.message ?? `La solicitud falló (${response.status}).`, response.status);
  }
  return payload;
}

export async function signIn(email, password) {
  const result = await api("/auth/login", {
    method: "POST",
    body: JSON.stringify({ email, password })
  });
  accessToken = result.accessToken;
  return result;
}

export function signOut() {
  accessToken = null;
}
