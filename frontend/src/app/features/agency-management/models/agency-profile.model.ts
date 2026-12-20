/** Champs modifiables du profil de l'agence (`PUT /api/gestion/agence`) : jamais de BCE, d'IPI ni de logo. */
export interface AgencyProfileRequest {
  name: string;
  legalForm: string | null;
  foundedYear: number | null;
  streetAndNumber: string | null;
  postalCode: string | null;
  city: string | null;
  region: string | null;
  phone: string | null;
  email: string | null;
  website: string | null;
  openingHours: string | null;
  description: string | null;
  serviceAreas: string[];
  propertyTypes: string[];
  languages: string[];
  services: string[];
}

/** Profil complet de l'agence de l'agent gestionnaire (`GET /api/gestion/agence`). */
export interface AgencyProfile extends AgencyProfileRequest {
  id: number;
  /** Numéro d'entreprise, en lecture seule. */
  bce: string | null;
  /** Numéro d'agrément IPI, en lecture seule. */
  ipiNumber: string | null;
  logoUrl: string | null;
}

/** Codes stables des listes fermées, identiques à `ReferentielGestionAgence` côté API. */
export const AGENCY_REGIONS = ['WALLONIE', 'BRUXELLES', 'FLANDRE'] as const;
export const AGENCY_LEGAL_FORMS = ['SRL', 'SA', 'SC', 'SNC', 'SCOMM', 'PERSONNE_PHYSIQUE'] as const;
export const AGENCY_PROPERTY_TYPES = [
  'APPARTEMENTS',
  'MAISONS_DE_MAITRE',
  'IMMEUBLES_DE_RAPPORT',
  'PROJETS_NEUFS',
  'PARKINGS',
  'COMMERCES',
] as const;
export const AGENCY_LANGUAGES = ['fr', 'nl', 'de', 'en', 'es', 'it'] as const;

export interface AgencyServiceOption {
  readonly code: string;
  readonly icon?: string;
  readonly materialIcon?: string;
}

/** Catalogue fixe des services proposés (codes identiques à `ReferentielGestionAgence.Services`). */
export const AGENCY_SERVICES: readonly AgencyServiceOption[] = [
  { code: 'VENTE', icon: 'icons/agency-management/service-sale.svg' },
  { code: 'LOCATION', icon: 'icons/agency-management/service-rental.svg' },
  { code: 'ESTIMATION', icon: 'icons/agency-management/service-estimation.svg' },
  { code: 'VISITES_VIRTUELLES', icon: 'icons/agency-management/service-virtual-tour.svg' },
  { code: 'ACCOMPAGNEMENT_NOTARIAL', icon: 'icons/agency-management/service-notary.svg' },
  { code: 'GESTION_LOCATIVE', materialIcon: 'vpn_key' },
  { code: 'SYNDIC', materialIcon: 'apartment' },
  { code: 'COURTAGE_CREDIT', materialIcon: 'account_balance' },
  { code: 'HOME_STAGING', materialIcon: 'chair' },
  { code: 'PHOTOS_PRO', materialIcon: 'photo_camera' },
  { code: 'CERTIFICAT_PEB', materialIcon: 'bolt' },
  { code: 'CONSEIL_INVESTISSEMENT', materialIcon: 'trending_up' },
  { code: 'VIAGER', materialIcon: 'handshake' },
  { code: 'ETAT_DES_LIEUX', materialIcon: 'fact_check' },
  { code: 'PROMOTION_NEUVE', materialIcon: 'domain_add' },
];

/** Limites partagées avec l'API (mêmes valeurs que `ReferentielGestionAgence`). */
export const AGENCY_LIMITS = {
  nameMaxLength: 120,
  textMaxLength: 200,
  descriptionMaxLength: 2000,
  serviceAreasMax: 30,
  serviceAreaMaxLength: 60,
  servicesMax: 10,
  foundedYearMin: 1800,
} as const;
