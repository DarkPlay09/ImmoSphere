import type { PropertySearchResult } from '../models/property-search-result.model';

import type { PropertySearchQuery } from '../models/property-search-api.model';

import type {
  PropertySearchFeature,
  PropertySearchFeatureId,
} from '../models/property-search-feature.model';

// ==========================================
// CONFIGURATION
// ==========================================

const FEATURE_KEYS = 'propertySearchFeatures';

const MAX_FEATURES = 3;

type EquipmentFilter =
  'garage' | 'parking' | 'jardin' | 'terrasse' | 'balcon' | 'ascenseur' | 'piscine';

interface EquipmentFeature {
  readonly filter: EquipmentFilter;

  readonly id: PropertySearchFeatureId;

  readonly icon: string;
}

const EQUIPMENT_FEATURES: readonly EquipmentFeature[] = [
  {
    filter: 'garage',
    id: 'garage',
    icon: 'garage',
  },
  {
    filter: 'parking',
    id: 'parking',
    icon: 'local_parking',
  },
  {
    filter: 'jardin',
    id: 'garden',
    icon: 'yard',
  },
  {
    filter: 'terrasse',
    id: 'terrace',
    icon: 'deck',
  },
  {
    filter: 'balcon',
    id: 'balcony',
    icon: 'balcony',
  },
  {
    filter: 'ascenseur',
    id: 'elevator',
    icon: 'elevator',
  },
  {
    filter: 'piscine',
    id: 'pool',
    icon: 'pool',
  },
];

// ==========================================
// VALIDATION DES VALEURS NUMÉRIQUES
// ==========================================

function isPositive(value: number | null | undefined): value is number {
  return typeof value === 'number' && Number.isFinite(value) && value > 0;
}

export function matchesMinimum(
  value: number,

  minimum: number | null | undefined,
): boolean {
  return isPositive(minimum) && value >= minimum;
}

// ==========================================
// CRÉATION DES CARACTÉRISTIQUES
// ==========================================

function numericFeature(
  id: PropertySearchFeatureId,

  icon: string,

  value: number,

  minimum?: number | null,
): PropertySearchFeature | null {
  if (!isPositive(value)) {
    return null;
  }

  return {
    id,

    icon,

    labelKey: `${FEATURE_KEYS}.${id}`,

    params: {
      count: value,
    },

    highlighted: matchesMinimum(
      value,

      minimum,
    ),
  };
}

// ==========================================
// CARACTÉRISTIQUES HABITUELLES
// ==========================================

function standardFeatures(
  property: PropertySearchResult,

  query: Readonly<PropertySearchQuery>,
): PropertySearchFeature[] {
  return [
    numericFeature(
      'bedrooms',

      'bed',

      property.bedrooms,

      query.nbChambresMin,
    ),

    numericFeature(
      'bathrooms',

      'bathtub',

      property.bathrooms,

      query.nbSdbMin,
    ),

    numericFeature(
      'area',

      'square_foot',

      property.areaM2,

      query.surfaceMin,
    ),
  ].filter((feature): feature is PropertySearchFeature => feature !== null);
}

// ==========================================
// ÉQUIPEMENTS CONFIRMÉS PAR LA RECHERCHE
// ==========================================

function requestedEquipment(query: Readonly<PropertySearchQuery>): PropertySearchFeature[] {
  return EQUIPMENT_FEATURES.filter((equipment) => query[equipment.filter] === true).map(
    (equipment) => ({
      id: equipment.id,

      icon: equipment.icon,

      labelKey: `${FEATURE_KEYS}.${equipment.id}`,

      highlighted: true,
    }),
  );
}

// ==========================================
// SÉLECTION FINALE DES CARACTÉRISTIQUES
// ==========================================

export function buildPropertySearchFeatures(
  property: PropertySearchResult,

  query: Readonly<PropertySearchQuery>,
): readonly PropertySearchFeature[] {
  const standard = standardFeatures(
    property,

    query,
  );

  const prioritized = [
    ...standard.filter((feature) => feature.highlighted),

    ...requestedEquipment(query),

    ...standard.filter((feature) => !feature.highlighted),
  ];

  return prioritized.slice(0, MAX_FEATURES);
}
