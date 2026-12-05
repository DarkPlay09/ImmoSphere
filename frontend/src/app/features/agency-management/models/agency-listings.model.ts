import type { CommercialStatus } from '../../../shared/properties/models/commercial-status.model';

/** Onglets de la liste : codes stables du paramètre `statut` de l'API. */
export const AGENCY_LISTING_TABS = ['PUBLIEE', 'BROUILLON', 'RETIREE', 'ARCHIVEE'] as const;

export type AgencyListingTab = (typeof AGENCY_LISTING_TABS)[number];

/** Ordres de tri proposés : codes stables du paramètre `tri` de l'API. */
export const AGENCY_LISTING_SORTS = ['RECENTES', 'PRIX_CROISSANT', 'PRIX_DECROISSANT'] as const;

export type AgencyListingSort = (typeof AGENCY_LISTING_SORTS)[number];

export type AgencyListingPublicationStatus = 'Brouillon' | 'Publiee' | 'Retiree' | 'RetireeParModeration';

/** Agent annonceur : identifiant, nom et photo, aucune coordonnée. */
export interface AgencyListingAgent {
  id: number;
  firstName: string;
  lastName: string;
  photoUrl: string | null;
}

/** Annonce d'un agent de l'agence (`GET /api/gestion/agence/annonces`). */
export interface AgencyListing {
  id: number;
  title: string;
  imageUrl: string | null;
  street: string | null;
  postalCode: string | null;
  city: string | null;
  price: number | null;
  livingArea: number | null;
  transactionType: string;
  publicationStatus: AgencyListingPublicationStatus;
  commercialStatus: CommercialStatus | null;
  archived: boolean;
  lastModifiedUtc: string | null;
  agent: AgencyListingAgent;
  /** Vrai si le gestionnaire connecté est l'annonceur : lui seul peut modifier l'annonce. */
  isOwnListing: boolean;
}

export interface AgencyListingsCounts {
  all: number;
  published: number;
  drafts: number;
  withdrawn: number;
  archived: number;
}

export interface AgencyListingsIndicators {
  active: number;
  underOption: number;
  drafts: number;
  soldThisQuarter: number;
}

export interface AgencyListingsPage {
  items: AgencyListing[];
  total: number;
  page: number;
  pageSize: number;
  counts: AgencyListingsCounts;
  indicators: AgencyListingsIndicators;
}

/** Filtres de la page ; `null` signifie « tous ». L'agence n'en fait jamais partie : l'API la déduit de la session. */
export interface AgencyListingsFilters {
  query: string;
  tab: AgencyListingTab | null;
  agentId: number | null;
  transactionTypeId: number | null;
  propertyTypeId: number | null;
  sort: AgencyListingSort;
  page: number;
}

export const DEFAULT_AGENCY_LISTINGS_FILTERS: AgencyListingsFilters = {
  query: '',
  tab: null,
  agentId: null,
  transactionTypeId: null,
  propertyTypeId: null,
  sort: 'RECENTES',
  page: 1,
};

/** Option d'une liste déroulante : libellé déjà traduit ou venant des données (nom d'agent, référentiel). */
export interface AgencyListingsOption {
  id: number;
  label: string;
}
