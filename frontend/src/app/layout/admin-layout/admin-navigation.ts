import type { AdminCounters } from '../../features/admin/models/admin-content.model';
import type { ManagementSidebarSection } from '../management/models/management-sidebar.model';

const ICONS = 'icons/admin';

/** Racine des routes de l'espace administrateur. */
export const ADMIN_ROOT = '/admin';

/** Compteur affiché en badge pour chaque entrée du menu qui en a un. */
const BADGE_COUNTERS: Readonly<Record<string, keyof AdminCounters>> = {
  'pro-requests': 'demandesPro',
  users: 'utilisateursSignales',
  'reported-listings': 'annoncesSignalees',
  'reported-reviews': 'avisSignales',
};

/** Ajoute les compteurs de l'API aux badges du menu ; un compteur nul masque le badge. */
export function withBadgeCounts(
  sections: readonly ManagementSidebarSection[],
  counters: AdminCounters | null,
): readonly ManagementSidebarSection[] {
  if (!counters) {
    return sections;
  }

  return sections.map((section) => ({
    ...section,
    links: section.links.map((link) => {
      const counterKey = BADGE_COUNTERS[link.id];
      return counterKey ? { ...link, count: counters[counterKey] || null } : link;
    }),
  }));
}

/**
 * Menu latéral de l'espace administrateur (maquette 326:11176).
 * Les badges sont complétés par {@link withBadgeCounts} avec les compteurs de l'API.
 */
export const ADMIN_NAVIGATION_SECTIONS: readonly ManagementSidebarSection[] = [
  {
    id: 'overview',
    titleKey: 'admin.navigation.overview',
    links: [
      {
        id: 'dashboard',
        labelKey: 'admin.navigation.dashboard',
        route: ADMIN_ROOT,
        iconSrc: `${ICONS}/nav-dashboard.svg`,
        exact: true,
      },
    ],
  },
  {
    id: 'validation',
    titleKey: 'admin.navigation.validation',
    links: [
      {
        id: 'pro-requests',
        labelKey: 'admin.navigation.proRequests',
        route: `${ADMIN_ROOT}/pro-requests`,
        iconSrc: `${ICONS}/nav-pro-requests.svg`,
      },
    ],
  },
  {
    id: 'moderation',
    titleKey: 'admin.navigation.moderation',
    links: [
      {
        id: 'users',
        labelKey: 'admin.navigation.users',
        route: `${ADMIN_ROOT}/users`,
        iconSrc: `${ICONS}/nav-users.svg`,
      },
      {
        id: 'all-listings',
        labelKey: 'admin.navigation.allListings',
        route: `${ADMIN_ROOT}/listings`,
        iconSrc: `${ICONS}/building.svg`,
      },
      {
        id: 'reported-listings',
        labelKey: 'admin.navigation.reportedListings',
        route: `${ADMIN_ROOT}/reported-listings`,
        iconSrc: `${ICONS}/nav-reported-listings.svg`,
        badgeTone: 'danger',
      },
      {
        id: 'reported-reviews',
        labelKey: 'admin.navigation.reportedReviews',
        route: `${ADMIN_ROOT}/reported-reviews`,
        iconSrc: `${ICONS}/nav-reported-reviews.svg`,
      },
    ],
  },
  {
    id: 'platform',
    titleKey: 'admin.navigation.platform',
    links: [
      {
        id: 'administrators',
        labelKey: 'admin.navigation.administrators',
        route: `${ADMIN_ROOT}/administrators`,
        iconSrc: `${ICONS}/nav-administrators.svg`,
      },
      {
        id: 'faq',
        labelKey: 'admin.navigation.faq',
        route: `${ADMIN_ROOT}/faq`,
        iconSrc: `${ICONS}/nav-faq.svg`,
      },
      {
        id: 'terms',
        labelKey: 'admin.navigation.terms',
        route: `${ADMIN_ROOT}/terms`,
        iconSrc: `${ICONS}/nav-terms.svg`,
      },
    ],
  },
  {
    id: 'account',
    titleKey: 'admin.navigation.account',
    links: [
      {
        id: 'profile',
        labelKey: 'admin.navigation.profile',
        route: `${ADMIN_ROOT}/profile`,
        iconSrc: `${ICONS}/nav-profile.svg`,
      },
    ],
  },
];
