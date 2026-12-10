import { getMapCityCenter } from '../data-access/map-city-centers';

// ==========================================
// CONFIGURATION
// ==========================================

export const SEARCH_RADIUS_OPTIONS = [5, 10, 15, 20, 25, 50, 100] as const;

export type SearchRadiusKm = (typeof SEARCH_RADIUS_OPTIONS)[number];

const EARTH_RADIUS_KM = 6371.0088;

// ==========================================
// MODÈLES DE RECHERCHE
// ==========================================

export interface RadiusPosition {
  readonly latitude: number;
  readonly longitude: number;
}

export interface PropertySearchArea {
  readonly center: RadiusPosition;
  readonly radiusKm: SearchRadiusKm;
}

export interface RadiusSearchProperty {
  readonly localite: string;
  readonly adresseConfidentielle: boolean;
  readonly position?: RadiusPosition | null;
  readonly positionApproximative?: RadiusPosition | null;
}

// ==========================================
// VALIDATION ET CENTRE DE RECHERCHE
// ==========================================

export function readSearchRadius(value: string | number | null | undefined): SearchRadiusKm | null {
  const radius = Number(value);

  return SEARCH_RADIUS_OPTIONS.find((option) => option === radius) ?? null;
}

function isValidPosition(position: RadiusPosition | null | undefined): position is RadiusPosition {
  return !!position &&
    Number.isFinite(position.latitude) && Math.abs(position.latitude) <= 90 &&
    Number.isFinite(position.longitude) && Math.abs(position.longitude) <= 180;
}

export function createSearchArea(location: string, radiusKm: SearchRadiusKm): PropertySearchArea | null {
  const center = getMapCityCenter(location.trim());

  if (!isValidPosition(center)) {
    return null;
  }

  return {
    center: { latitude: center.latitude, longitude: center.longitude },
    radiusKm,
  };
}

// ==========================================
// CALCUL DE LA DISTANCE GÉOGRAPHIQUE
// ==========================================

function toRadians(value: number): number {
  return value * Math.PI / 180;
}

export function distanceInKilometers(origin: RadiusPosition, destination: RadiusPosition): number {
  const latitudeDifference = toRadians(destination.latitude - origin.latitude);
  const longitudeDifference = toRadians(destination.longitude - origin.longitude);

  const haversine = Math.sin(latitudeDifference / 2) ** 2 +
    Math.cos(toRadians(origin.latitude)) * Math.cos(toRadians(destination.latitude)) *
    Math.sin(longitudeDifference / 2) ** 2;

  return 2 * EARTH_RADIUS_KM * Math.asin(Math.sqrt(Math.min(1, Math.max(0, haversine))));
}

// ==========================================
// LOCALISATION PUBLIQUE ET FILTRAGE
// ==========================================

export function resolveRadiusPosition(property: RadiusSearchProperty): RadiusPosition | null {
  // Ne jamais exploiter les coordonnées exactes d'une adresse confidentielle.
  if (!property.adresseConfidentielle && isValidPosition(property.position)) {
    return property.position;
  }

  const center = property.positionApproximative === undefined
    ? getMapCityCenter(property.localite)
    : property.positionApproximative;

  return isValidPosition(center) ? center : null;
}

export function matchesSearchRadius(property: RadiusSearchProperty, area: PropertySearchArea): boolean {
  const position = resolveRadiusPosition(property);

  return position !== null && distanceInKilometers(area.center, position) <= area.radiusKm;
}
