import { COMMERCIAL_STATUS_KEYS, getCommercialStatusLabelKey } from '../../../../shared/properties/models/commercial-status.model';
import { toLocale } from '../../../../shared/utils/format-rating';
import { getMonogram } from '../../../../shared/utils/profile-initials';
import { apiErrorCode, loadErrorKey as managementLoadErrorKey } from '../../forms/agency-api-errors';
import {
  AGENCY_LISTING_TABS,
  AgencyListing,
  AgencyListingAgent,
  AgencyListingTab,
  AgencyListingsCounts,
  AgencyListingsFilters,
} from '../../models/agency-listings.model';

const LISTINGS_KEYS = 'agencyManagement.listings';

/** Paramètre d'URL qui sélectionne un onglet à l'ouverture de la page (liens du tableau de bord, US 26.9). */
export const LISTING_TAB_QUERY_PARAM = 'statut';

/** Libellé du type de transaction « Location » dans le référentiel : son prix est mensuel, sans prix au m². */
const RENTAL_TRANSACTION = 'location';

/** État commercial d'un bien vendu (non modifiable tant que la vente n'est pas annulée). */
export const SOLD_COMMERCIAL_STATUS = 'Vendu';

export function isSoldListing(listing: AgencyListing): boolean {
  return listing.commercialStatus === SOLD_COMMERCIAL_STATUS;
}

/** Le gestionnaire modifie toute annonce non vendue de son agence ; l'agent simple uniquement les siennes. */
export function canManageListing(listing: AgencyListing, isManager: boolean): boolean {
  return (isManager || listing.isOwnListing) && !isSoldListing(listing);
}

/** Étiquette affichée : clé de traduction et variante de style (BEM). */
export interface ListingBadge {
  key: string;
  modifier: string;
}

export function isRental(listing: AgencyListing): boolean {
  return listing.transactionType.trim().toLowerCase() === RENTAL_TRANSACTION;
}

/** Prix entier en euros selon la langue du site (« 285 000 € » en français). */
export function formatPrice(price: number, language: string | null | undefined): string {
  return new Intl.NumberFormat(toLocale(language), {
    style: 'currency',
    currency: 'EUR',
    maximumFractionDigits: 0,
  }).format(price);
}

/** Prix au mètre carré d'une vente ; `null` pour une location ou sans prix ni surface habitable. */
export function pricePerSquareMeter(listing: AgencyListing): number | null {
  if (isRental(listing) || listing.price === null || !listing.livingArea) {
    return null;
  }
  return Math.round(listing.price / listing.livingArea);
}

/** Date courte de la dernière modification (« 14 oct. 2026 »). */
export function formatShortDate(isoDate: string | null, language: string | null | undefined): string | null {
  if (!isoDate) {
    return null;
  }
  return new Intl.DateTimeFormat(toLocale(language), { day: 'numeric', month: 'short', year: 'numeric' }).format(
    new Date(isoDate),
  );
}

/** Adresse de la ligne comme sur la maquette : « Liège 4000 - Quai de la Meuse » (la rue peut être masquée). */
export function listingLocation(listing: AgencyListing): string {
  const city = [listing.city, listing.postalCode].filter(Boolean).join(' ');
  return [city, listing.street].filter(Boolean).join(' - ');
}

/** Statut de publication, avec les libellés de la page personnelle « Mes annonces ». */
export function publicationBadge(listing: AgencyListing): ListingBadge {
  switch (listing.publicationStatus) {
    case 'Publiee':
      return { key: 'myProperties.publication.published', modifier: 'published' };
    case 'Brouillon':
      return { key: 'myProperties.publication.draft', modifier: 'draft' };
    default:
      return { key: 'myProperties.publication.withdrawn', modifier: 'withdrawn' };
  }
}

/** État du bien : archivé, état commercial (libellés de la page personnelle) ou « Non renseigné ». */
export function commercialBadge(listing: AgencyListing): ListingBadge {
  if (listing.archived) {
    return { key: `${LISTINGS_KEYS}.archived`, modifier: 'unknown' };
  }
  const status = listing.commercialStatus;
  return {
    key: getCommercialStatusLabelKey(status),
    modifier: status ? COMMERCIAL_STATUS_KEYS[status] : 'unknown',
  };
}

export function agentFullName(agent: AgencyListingAgent): string {
  return `${agent.firstName} ${agent.lastName}`.trim();
}

/** Initiales des deux premiers mots qui contiennent des lettres (même calcul que la page Équipe). */
export function agentInitials(agent: AgencyListingAgent): string {
  return getMonogram(agentFullName(agent));
}

/** Nombre d'annonces de l'onglet ; `null` désigne « Toutes ». */
export function tabCount(counts: AgencyListingsCounts, tab: AgencyListingTab | null): number {
  switch (tab) {
    case 'PUBLIEE':
      return counts.published;
    case 'BROUILLON':
      return counts.drafts;
    case 'RETIREE':
      return counts.withdrawn;
    case 'ARCHIVEE':
      return counts.archived;
    default:
      return counts.all;
  }
}

export function pageCount(total: number, pageSize: number): number {
  return Math.max(1, Math.ceil(total / pageSize));
}

/** Première et dernière annonce affichées (« Affichage de 1 à 6 sur 36 annonces »). */
export function pageRange(page: number, pageSize: number, total: number): { from: number; to: number; total: number } {
  if (total === 0) {
    return { from: 0, to: 0, total };
  }
  const from = (page - 1) * pageSize + 1;
  return { from, to: Math.min(page * pageSize, total), total };
}

/** Message de l'état vide : aucune annonce dans l'agence, ou aucun résultat pour les filtres en cours. */
export function emptyStateKeys(filters: AgencyListingsFilters): { title: string; description: string } {
  const filtered =
    filters.query.trim() !== '' ||
    filters.tab !== null ||
    filters.agentId !== null ||
    filters.transactionTypeId !== null ||
    filters.propertyTypeId !== null;
  const state = filtered ? 'noResult' : 'empty';
  return { title: `${LISTINGS_KEYS}.${state}.title`, description: `${LISTINGS_KEYS}.${state}.description` };
}

/** Message d'un échec de chargement : code de l'espace de gestion traduit, sinon réseau ou serveur. */
export function loadErrorKey(error: unknown): string {
  return managementLoadErrorKey(error, LISTINGS_KEYS);
}

/** Code traduit pour l'échec d'une action gestionnaire (réattribution, annulation de vente). */
export function listingActionErrorKey(error: unknown, fallbackKey: string): string {
  const code = apiErrorCode(error);
  switch (code) {
    case 'AGENCE_MANAGER_REQUIRED':
      return 'agencyManagement.errors.AGENCE_MANAGER_REQUIRED';
    case 'AGENT_NOT_IN_AGENCY':
      return `${LISTINGS_KEYS}.reassign.errors.notInAgency`;
    case 'AGENT_NOT_ACTIVE':
      return `${LISTINGS_KEYS}.reassign.errors.notActive`;
    case 'BIEN_NOT_FOUND':
      return `${LISTINGS_KEYS}.reassign.errors.notFound`;
    case 'BIEN_SOLD_ONLY':
      return `${LISTINGS_KEYS}.cancelSale.errors.notSold`;
    default:
      return fallbackKey;
  }
}

/** Onglet lu dans l'URL (`?statut=BROUILLON`, liens du tableau de bord), sinon `null` (« Toutes »). */
export function parseListingTab(value: string | null): AgencyListingTab | null {
  return AGENCY_LISTING_TABS.find((tab) => tab === value) ?? null;
}

/** Identifiant positif lu dans l'URL (`?agent=12`), sinon `null`. */
export function parsePositiveId(value: string | null): number | null {
  const id = Number(value);
  return Number.isInteger(id) && id > 0 ? id : null;
}
