export const REQUEST_STATUSES = Object.freeze([
  "Programada",
  "En camino",
  "Completada"
]);

export const QUITO_BOUNDS = Object.freeze({
  minLatitude: -0.45,
  maxLatitude: -0.04,
  minLongitude: -78.65,
  maxLongitude: -78.30
});

export function isInsideQuitoBounds(latitude, longitude) {
  return Number.isFinite(latitude) && Number.isFinite(longitude) &&
    latitude >= QUITO_BOUNDS.minLatitude && latitude <= QUITO_BOUNDS.maxLatitude &&
    longitude >= QUITO_BOUNDS.minLongitude && longitude <= QUITO_BOUNDS.maxLongitude;
}

export function validateNewRequest(input, rules = []) {
  const errors = {};
  const material = String(input.material ?? "").trim();
  const quantity = Number(input.quantity);
  const address = String(input.address ?? "").trim();
  const description = String(input.description ?? "").trim();
  const latitudeValue = String(input.latitude ?? "").trim();
  const longitudeValue = String(input.longitude ?? "").trim();
  const latitude = Number(latitudeValue);
  const longitude = Number(longitudeValue);

  const rule = rules.find(item => item.isActive && item.material === material);
  if (!rule) {
    errors.material = "Selecciona un material habilitado para recolección.";
  } else if (!Number.isFinite(quantity) ||
      quantity < Number(rule.minimumQuantityKg) || quantity > Number(rule.maximumQuantityKg)) {
    errors.quantity = `La cantidad de ${material} debe estar entre ${rule.minimumQuantityKg} y ${rule.maximumQuantityKg} kg.`;
  }
  if (address.length > 120) errors.address = "La dirección no puede superar 120 caracteres.";
  if (!latitudeValue || !longitudeValue || !isInsideQuitoBounds(latitude, longitude)) {
    errors.location = "Selecciona un punto dentro del área aproximada de Quito en el mapa.";
  }
  if (description.length > 240) errors.description = "La descripción no puede superar 240 caracteres.";

  return errors;
}

