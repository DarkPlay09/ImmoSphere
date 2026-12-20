import { AgenceSpecifications } from '../models/agence.model';

export interface TranslatableLabel {
  readonly key: string | null;
  readonly fallback: string;
}

const PROPERTY_TYPE_KEYS: Record<string, string> = {
  appartements: 'agences.detail.propertyTypeValues.APPARTEMENTS',
  maisonsdemaitre: 'agences.detail.propertyTypeValues.MAISONS_DE_MAITRE',
  immeublesderapport: 'agences.detail.propertyTypeValues.IMMEUBLES_DE_RAPPORT',
  projetsneufs: 'agences.detail.propertyTypeValues.PROJETS_NEUFS',
  parkings: 'agences.detail.propertyTypeValues.PARKINGS',
  commerces: 'agences.detail.propertyTypeValues.COMMERCES',
};

const SERVICE_KEYS: Record<string, string> = {
  vente: 'agences.detail.serviceValues.VENTE',
  location: 'agences.detail.serviceValues.LOCATION',
  estimation: 'agences.detail.serviceValues.ESTIMATION',
  visitesvirtuelles: 'agences.detail.serviceValues.VISITES_VIRTUELLES',
  accompagnementnotarial: 'agences.detail.serviceValues.ACCOMPAGNEMENT_NOTARIAL',
  gestionlocative: 'agences.detail.serviceValues.GESTION_LOCATIVE',
  syndic: 'agences.detail.serviceValues.SYNDIC',
  courtagecredit: 'agences.detail.serviceValues.COURTAGE_CREDIT',
  homestaging: 'agences.detail.serviceValues.HOME_STAGING',
  photospro: 'agences.detail.serviceValues.PHOTOS_PRO',
  certificatpeb: 'agences.detail.serviceValues.CERTIFICAT_PEB',
  conseilinvestissement: 'agences.detail.serviceValues.CONSEIL_INVESTISSEMENT',
  viager: 'agences.detail.serviceValues.VIAGER',
  etatdeslieux: 'agences.detail.serviceValues.ETAT_DES_LIEUX',
  promotionneuve: 'agences.detail.serviceValues.PROMOTION_NEUVE',
};

const LANGUAGE_KEYS: Record<string, string> = {
  fr: 'agences.detail.languages.fr',
  nl: 'agences.detail.languages.nl',
  de: 'agences.detail.languages.de',
  en: 'agences.detail.languages.en',
  es: 'agences.detail.languages.es',
  it: 'agences.detail.languages.it',
};

const TAG_KEYS: Record<string, string> = {
  ...PROPERTY_TYPE_KEYS,
  ...SERVICE_KEYS,
  proximitedestransports: 'agences.detail.tagValues.PROXIMITE_TRANSPORTS',
  isolationrenforcee: 'agences.detail.tagValues.ISOLATION_RENFORCEE',
  espaceexterieur: 'agences.detail.tagValues.ESPACE_EXTERIEUR',
  maisons: 'agences.detail.tagValues.MAISONS',
  maisons4facades: 'agences.detail.tagValues.MAISONS_4_FACADES',
  terrains: 'agences.detail.tagValues.TERRAINS',
  villas: 'agences.detail.tagValues.VILLAS',
  studios: 'agences.detail.tagValues.STUDIOS',
  investissement: 'agences.detail.tagValues.INVESTISSEMENT',
  gestionlocative: 'agences.detail.tagValues.GESTION_LOCATIVE',
  residentiel: 'agences.detail.tagValues.RESIDENTIEL',
  neuf: 'agences.detail.tagValues.NEUF',
  biensdexception: 'agences.detail.tagValues.BIENS_EXCEPTION',
};

/** Normalise un code ou libellé (sans accents, casse ni séparateurs) pour le relier à sa clé i18n. */
function normalizeToken(value: string): string {
  return value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[^a-zA-Z0-9]/g, '')
    .toLowerCase();
}

const LISTED_PROPERTY_TYPE_KEYS: Record<string, string> = {
  maison: 'agences.detail.soldProperties.types.house',
  appartement: 'agences.detail.soldProperties.types.apartment',
  studio: 'agences.detail.soldProperties.types.studio',
  villa: 'agences.detail.soldProperties.types.villa',
  terrain: 'agences.detail.soldProperties.types.land',
  commercebureau: 'agences.detail.soldProperties.types.commercial',
};

export function resolveListedPropertyTypeKey(value: string): string | null {
  return LISTED_PROPERTY_TYPE_KEYS[normalizeToken(value)] ?? null;
}

export function resolvePropertyTypeKey(value: string): string | null {
  return PROPERTY_TYPE_KEYS[normalizeToken(value)] ?? null;
}

export function resolveServiceKey(value: string): string | null {
  return SERVICE_KEYS[normalizeToken(value)] ?? null;
}

export function resolveLanguageKey(code: string): string | null {
  return LANGUAGE_KEYS[code.trim().toLowerCase()] ?? null;
}

export function resolveAgenceTagKey(tag: string): string | null {
  return TAG_KEYS[normalizeToken(tag)] ?? null;
}

/** Découpe une liste séparée par des virgules et associe chaque code connu à sa clé de traduction. */
export function parseSpecItems(
  raw: string,
  resolver: (token: string) => string | null,
): TranslatableLabel[] {
  return raw
    .split(',')
    .map((part) => part.trim())
    .filter(Boolean)
    .map((fallback) => ({ key: resolver(fallback), fallback }));
}

export function hasAgenceSpecifications(specifications: AgenceSpecifications): boolean {
  return Boolean(
    specifications.zone.trim() ||
      specifications.propertyTypes.trim() ||
      specifications.transactionPoles.trim() ||
      specifications.languages.length > 0,
  );
}
