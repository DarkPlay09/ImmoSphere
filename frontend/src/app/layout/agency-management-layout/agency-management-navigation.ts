import type { ManagementSidebarSection } from '../management/models/management-sidebar.model';

const ICONS = 'icons/agency-management';

/** Racine des routes de l'espace de gestion de l'agence. */
export const AGENCY_MANAGEMENT_ROOT = '/agency';

/**
 * Menu de l'espace de gestion, tel que la maquette (UC26).
 * Une entrée sans route (`null`) reste visible mais inactive tant que sa page n'existe pas.
 */
export const AGENCY_MANAGEMENT_SECTIONS: readonly ManagementSidebarSection[] = [
  {
    id: 'main',
    titleKey: 'agencyManagement.navigation.main',
    links: [
      { id: 'dashboard', labelKey: 'agencyManagement.navigation.dashboard', route: AGENCY_MANAGEMENT_ROOT, iconSrc: `${ICONS}/nav-dashboard.svg`, exact: true },
      { id: 'listings', labelKey: 'agencyManagement.navigation.listings', route: `${AGENCY_MANAGEMENT_ROOT}/properties`, iconSrc: `${ICONS}/nav-listings.svg` },
      { id: 'appointments', labelKey: 'agencyManagement.navigation.appointments', route: `${AGENCY_MANAGEMENT_ROOT}/appointments`, iconSrc: `${ICONS}/nav-appointments.svg` },
    ],
  },
  {
    id: 'agency',
    titleKey: 'agencyManagement.navigation.agency',
    links: [
      { id: 'team', labelKey: 'agencyManagement.navigation.team', route: `${AGENCY_MANAGEMENT_ROOT}/team`, iconSrc: `${ICONS}/nav-team.svg` },
      { id: 'reviews', labelKey: 'agencyManagement.navigation.reviews', route: `${AGENCY_MANAGEMENT_ROOT}/reviews`, iconSrc: `${ICONS}/nav-reviews.svg` },
      { id: 'information', labelKey: 'agencyManagement.navigation.information', route: `${AGENCY_MANAGEMENT_ROOT}/information`, iconSrc: `${ICONS}/nav-information.svg` },
    ],
  },
  {
    id: 'account',
    titleKey: 'agencyManagement.navigation.account',
    links: [
      { id: 'subscription', labelKey: 'agencyManagement.navigation.subscription', route: `${AGENCY_MANAGEMENT_ROOT}/subscription`, iconSrc: `${ICONS}/nav-subscription.svg` },
      { id: 'profile', labelKey: 'agencyManagement.navigation.profile', route: `${AGENCY_MANAGEMENT_ROOT}/profile`, iconSrc: `${ICONS}/nav-profile.svg` },
    ],
  },
];

/** Entrées ouvertes à l'agent simple : les pages d'administration de l'agence restent réservées au gestionnaire. */
const AGENT_LINK_IDS: ReadonlySet<string> = new Set(['dashboard', 'listings', 'appointments', 'profile']);

/** Menu selon le rôle : complet pour le gestionnaire, sans les 4 pages d'agence pour l'agent simple. */
export function agencyNavigationFor(isManager: boolean): readonly ManagementSidebarSection[] {
  if (isManager) {
    return AGENCY_MANAGEMENT_SECTIONS;
  }

  return AGENCY_MANAGEMENT_SECTIONS.map((section) => ({
    ...section,
    links: section.links.filter((link) => AGENT_LINK_IDS.has(link.id)),
  })).filter((section) => section.links.length > 0);
}
