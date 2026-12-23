import type { AdminCounters } from '../../models/admin-content.model';

/** Icône SVG avec ses dimensions d'origine (les attributs width et height ne sont jamais forcés). */
export interface DashboardIcon {
  readonly src: string;
  readonly width: number;
  readonly height: number;
}

export type DashboardTone = 'lavender' | 'sand' | 'danger' | 'muted';

export interface DashboardMetricCard {
  readonly id: string;
  readonly counter: keyof AdminCounters;
  readonly labelKey: string;
  readonly linkLabelKey: string;
  readonly route: string;
  readonly queryParams?: Readonly<Record<string, string>>;
  readonly icon: DashboardIcon;
  readonly tone: DashboardTone;
}

export interface DashboardPriorityAction {
  readonly id: string;
  readonly counter: keyof AdminCounters;
  readonly titleKey: string;
  readonly countKey: string;
  readonly route: string;
  readonly queryParams?: Readonly<Record<string, string>>;
  readonly icon: DashboardIcon;
  readonly tone: DashboardTone;
}

export interface DashboardShortcutCard {
  readonly id: string;
  readonly titleKey: string;
  readonly descriptionKey: string;
  readonly actionKey: string;
  readonly route: string;
  readonly icon: DashboardIcon;
}

const ICONS = {
  proRequests: { src: 'icons/admin/stat-pro-requests.svg', width: 12, height: 15 },
  reportedUsers: { src: 'icons/admin/stat-reported-users.svg', width: 15, height: 13 },
  reportedListings: { src: 'icons/admin/stat-reported-listings.svg', width: 11, height: 13 },
  reportedReviews: { src: 'icons/admin/stat-reported-reviews.svg', width: 15, height: 15 },
} as const satisfies Record<string, DashboardIcon>;

/** Cartes de compteurs en haut du tableau de bord (maquette 323:2597). */
export const DASHBOARD_METRICS: readonly DashboardMetricCard[] = [
  {
    id: 'pro-requests',
    counter: 'demandesPro',
    labelKey: 'admin.dashboard.metrics.proRequests',
    linkLabelKey: 'admin.dashboard.links.proRequests',
    route: '/admin/pro-requests',
    icon: ICONS.proRequests,
    tone: 'lavender',
  },
  {
    id: 'reported-users',
    counter: 'utilisateursSignales',
    labelKey: 'admin.dashboard.metrics.reportedUsers',
    linkLabelKey: 'admin.dashboard.links.reportedUsers',
    route: '/admin/users',
    icon: ICONS.reportedUsers,
    tone: 'sand',
  },
  {
    id: 'reported-listings',
    counter: 'annoncesSignalees',
    labelKey: 'admin.dashboard.metrics.reportedListings',
    linkLabelKey: 'admin.dashboard.links.reportedListings',
    route: '/admin/listings',
    queryParams: { tab: 'reported' },
    icon: ICONS.reportedListings,
    tone: 'danger',
  },
  {
    id: 'reported-reviews',
    counter: 'avisSignales',
    labelKey: 'admin.dashboard.metrics.reportedReviews',
    linkLabelKey: 'admin.dashboard.links.reportedReviews',
    route: '/admin/reported-reviews',
    icon: ICONS.reportedReviews,
    tone: 'muted',
  },
];

/** Bloc « Actions prioritaires » : un raccourci par file de travail, avec son volume. */
export const DASHBOARD_PRIORITY_ACTIONS: readonly DashboardPriorityAction[] = DASHBOARD_METRICS.map((metric) => ({
  id: metric.id,
  counter: metric.counter,
  titleKey: `admin.dashboard.priority.${metric.counter}.title`,
  countKey: `admin.dashboard.priority.${metric.counter}.count`,
  route: metric.route,
  queryParams: metric.queryParams,
  icon: metric.icon,
  tone: metric.tone,
}));

/** Bloc « Gestion de la plateforme ». */
export const DASHBOARD_SHORTCUTS: readonly DashboardShortcutCard[] = [
  {
    id: 'faq',
    titleKey: 'admin.dashboard.shortcuts.faqTitle',
    descriptionKey: 'admin.dashboard.shortcuts.faqDescription',
    actionKey: 'admin.dashboard.shortcuts.manage',
    route: '/admin/faq',
    icon: { src: 'icons/admin/nav-faq.svg', width: 17, height: 17 },
  },
  {
    id: 'terms',
    titleKey: 'admin.navigation.terms',
    descriptionKey: 'admin.dashboard.shortcuts.termsDescription',
    actionKey: 'admin.dashboard.shortcuts.edit',
    route: '/admin/terms',
    icon: { src: 'icons/admin/nav-terms.svg', width: 14, height: 17 },
  },
  {
    id: 'administrators',
    titleKey: 'admin.navigation.administrators',
    descriptionKey: 'admin.dashboard.shortcuts.administratorsDescription',
    actionKey: 'admin.dashboard.shortcuts.open',
    route: '/admin/administrators',
    icon: { src: 'icons/admin/nav-administrators.svg', width: 14, height: 17 },
  },
];
