import type { Property } from '../models/property.model';

import type { PropertyPosition } from '../models/property-position.model';

import type {
  BelgiumRegion,
  PropertyMapItem,
  PropertyMapKind,
} from '../../notaries/models/property-map-tiem.model';

import { getMapCityCenter, normalizeCity } from '../data-access/map-city-centers';

import type { PropertyAdvertiser } from '../models/property-advertiser.model';

// ==========================================
// MODÈLES DE LOCALISATION
// ==========================================

export interface PropertyMapLocation {
  readonly province?: string | null;

  readonly addressConfidential?: boolean;

  readonly position?: PropertyPosition | null;
  readonly positionApproximative?: PropertyPosition | null;
}

export type MappedProperty = PropertyMapItem & {
  title: string;

  advertiser?: PropertyAdvertiser | null;
};

export function groupConfidentialMapProperties(
  properties: readonly PropertyMapItem[],
): PropertyMapItem[][] {
  const groups: PropertyMapItem[][] = [];
  const groupsByCenter = new Map<string, PropertyMapItem[]>();

  for (const property of properties) {
    if (property.locationPrecision !== 'confidential') {
      groups.push([property]);
      continue;
    }

    // Les coordonnées d’un marqueur confidentiel proviennent déjà du repère public.
    const center = `${property.latitude},${property.longitude}`;
    const group = groupsByCenter.get(center);
    if (group) {
      group.push(property);
    } else {
      const newGroup = [property];
      groupsByCenter.set(center, newGroup);
      groups.push(newGroup);
    }
  }

  return groups;
}

// ==========================================
// VALIDATION DES COORDONNÉES
// ==========================================

export function publicMapPosition(
  confidential: boolean | undefined,

  position: PropertyPosition | null | undefined,
): PropertyPosition | null {
  if (confidential !== false || !position) {
    return null;
  }

  if (
    !Number.isFinite(position.latitude) ||
    !Number.isFinite(position.longitude) ||
    position.latitude < -90 ||
    position.latitude > 90 ||
    position.longitude < -180 ||
    position.longitude > 180 ||
    (position.latitude === 0 && position.longitude === 0)
  ) {
    return null;
  }

  return {
    latitude: position.latitude,

    longitude: position.longitude,
  };
}

// ==========================================
// DÉTERMINATION DE LA RÉGION
// ==========================================

export function mapProvinceRegion(province: string | null | undefined): BelgiumRegion | null {
  const value = normalizeCity(province ?? '');

  switch (value) {
    case 'brabant wallon':
    case 'hainaut':
    case 'liege':
    case 'luxembourg':
    case 'namur':
      return 'wallonia';

    case 'anvers':
    case 'antwerpen':
    case 'limbourg':
    case 'limburg':
    case 'brabant flamand':
    case 'vlaams-brabant':
    case 'flandre occidentale':
    case 'flandre-occidentale':
    case 'flandre orientale':
    case 'flandre-orientale':
    case 'west-vlaanderen':
    case 'oost-vlaanderen':
      return 'flanders';

    case 'bruxelles':
    case 'brussel':
    case 'bruxelles-capitale':
    case 'region de bruxelles-capitale':
      return 'brussels';

    default:
      return null;
  }
}

// ==========================================
// TYPE DE BIEN
// ==========================================

function mapPropertyKind(title: string): PropertyMapKind {
  const value = title.toLowerCase();

  if (value.includes('penthouse')) {
    return 'penthouse';
  }

  if (value.includes('villa')) {
    return 'villa';
  }

  if (value.includes('maison')) {
    return 'house';
  }

  return 'apartment';
}

// ==========================================
// CONVERSION VERS UN MARQUEUR LEAFLET
// ==========================================

export function mapPropertyToMarker(
  property: Property,

  location: PropertyMapLocation,
): MappedProperty | null {
  const exactPosition = publicMapPosition(
    location.addressConfidential,

    location.position,
  );

  const cityCenter = getMapCityCenter(property.city);

  const approximatePosition = location.positionApproximative === undefined
    ? cityCenter
    : publicMapPosition(false, location.positionApproximative);
  const position = exactPosition ?? approximatePosition;

  if (!position) {
    return null;
  }

  const region = mapProvinceRegion(location.province) ?? cityCenter?.region ?? null;

  return {
    id: property.id,

    title: property.title,

    price: property.price,

    city: property.city,

    postalCode: property.postalCode,

    region,

    latitude: position.latitude,

    longitude: position.longitude,

    kind: mapPropertyKind(property.title),

    imageUrl: property.imageUrl,

    peb: property.peb,

    locationPrecision:
      location.addressConfidential === true
        ? 'confidential'
        : exactPosition
          ? 'exact'
          : 'approximate',
  };
}
