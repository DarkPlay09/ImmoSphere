import { Params } from '@angular/router';

import { toLocale } from '../../../../shared/utils/format-rating';
import { loadErrorKey as managementLoadErrorKey } from '../../forms/agency-api-errors';
import { AgencyDashboardCounts } from '../../models/agency-dashboard.model';
import { APPOINTMENT_REQUEST_QUERY_PARAM, BELGIUM_TIMEZONE } from '../agency-appointments/agency-appointments-view';
import { LISTING_TAB_QUERY_PARAM } from '../agency-listings/agency-listings-view';

export const DASHBOARD_KEYS = 'agencyManagement.dashboard';

const ICONS = 'icons/agency-dashboard';
const LISTINGS_ROUTE = '/agency/properties';
const APPOINTMENTS_ROUTE = '/agency/appointments';

/** Variante de style d'une carte de chiffre : « warning » pour les demandes à confirmer (maquette 336:78). */
export type DashboardStatTone = 'accent' | 'neutral' | 'warning' | 'soft';

/** Icône SVG de la maquette avec ses dimensions d'origine. */
export interface DashboardIcon {
  src: string;
  width: number;
  height: number;
}

/** Carte de chiffre prête à afficher. */
export interface DashboardStatCard {
  id: keyof AgencyDashboardCounts;
  labelKey: string;
  linkKey: string;
  value: number;
  tone: DashboardStatTone;
  icon: DashboardIcon;
  arrow: DashboardIcon;
  route: string;
  queryParams: Params | null;
}

type StatCardDefinition = Omit<DashboardStatCard, 'value'>;

const ARROW_SIZE = 9.33333;

function arrow(name: string): DashboardIcon {
  return { src: `${ICONS}/${name}.svg`, width: ARROW_SIZE, height: ARROW_SIZE };
}

/** Les quatre cartes de la maquette (336:44), dans l'ordre, avec la page ouverte par leur lien. */
const STAT_CARDS: readonly StatCardDefinition[] = [
  {
    id: 'activeListings',
    labelKey: `${DASHBOARD_KEYS}.stats.activeListings`,
    linkKey: `${DASHBOARD_KEYS}.stats.activeListingsLink`,
    tone: 'accent',
    icon: { src: `${ICONS}/stat-active.svg`, width: 19.25, height: 19.25 },
    arrow: arrow('arrow-primary'),
    route: LISTINGS_ROUTE,
    queryParams: { [LISTING_TAB_QUERY_PARAM]: 'PUBLIEE' },
  },
  {
    id: 'drafts',
    labelKey: `${DASHBOARD_KEYS}.stats.drafts`,
    linkKey: `${DASHBOARD_KEYS}.stats.draftsLink`,
    tone: 'neutral',
    icon: { src: `${ICONS}/stat-drafts.svg`, width: 17.4167, height: 18.3333 },
    arrow: arrow('arrow-muted'),
    route: LISTINGS_ROUTE,
    queryParams: { [LISTING_TAB_QUERY_PARAM]: 'BROUILLON' },
  },
  {
    id: 'pendingVisits',
    labelKey: `${DASHBOARD_KEYS}.stats.pendingVisits`,
    linkKey: `${DASHBOARD_KEYS}.stats.pendingVisitsLink`,
    tone: 'warning',
    icon: { src: `${ICONS}/stat-pending.svg`, width: 17.4167, height: 19.25 },
    arrow: arrow('arrow-warning'),
    route: APPOINTMENTS_ROUTE,
    queryParams: null,
  },
  {
    id: 'pendingModifications',
    labelKey: `${DASHBOARD_KEYS}.stats.pendingModifications`,
    linkKey: `${DASHBOARD_KEYS}.stats.pendingModificationsLink`,
    tone: 'soft',
    icon: { src: `${ICONS}/stat-changes.svg`, width: 19.25, height: 20.1667 },
    arrow: arrow('arrow-muted'),
    route: APPOINTMENTS_ROUTE,
    queryParams: null,
  },
];

/** Cartes de chiffres avec les valeurs de l'agence. */
export function dashboardStatCards(counts: AgencyDashboardCounts): DashboardStatCard[] {
  return STAT_CARDS.map((card) => ({ ...card, value: counts[card.id] }));
}

/** « Thomas D. » : prénom et initiale du nom, comme la colonne Agent de la maquette. */
export function shortPersonName(firstName: string, lastName: string): string {
  const initial = lastName.trim().charAt(0);
  return [firstName.trim(), initial ? `${initial.toUpperCase()}.` : ''].filter(Boolean).join(' ');
}

/** Paramètres qui ouvrent le tiroir d'une demande sur la page « Rendez-vous ». */
export function appointmentRequestQueryParams(appointmentId: number): Params {
  return { [APPOINTMENT_REQUEST_QUERY_PARAM]: appointmentId };
}

export function loadErrorKey(error: unknown): string {
  return managementLoadErrorKey(error, DASHBOARD_KEYS);
}

/** Date d'une demande en heure belge, sans le jour de la semaine (« 16 octobre 2026 », maquette 336:158). */
export function formatRequestDate(isoUtc: string, language: string | null | undefined): string {
  return new Intl.DateTimeFormat(toLocale(language), {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
    timeZone: BELGIUM_TIMEZONE,
  }).format(new Date(isoUtc));
}

/** Pastille « N nouvelles » à côté du titre des demandes ; masquée quand aucune demande n'attend. */
export function newRequestsBadgeKey(count: number): string | null {
  if (count <= 0) {
    return null;
  }
  return `${DASHBOARD_KEYS}.requests.${count === 1 ? 'newOne' : 'newMany'}`;
}
