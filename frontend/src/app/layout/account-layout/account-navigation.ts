import type { ManagementSidebarSection } from '../management/models/management-sidebar.model';

const ICONS = 'icons/agency-management';

export function accountNavigationFor(
  role: string | null | undefined,
  favoritesCount: number,
): readonly ManagementSidebarSection[] {
  const professional =
    role === 'Agent immobilier' || role === 'Agent gestionnaire' || role === 'Notaire';

  return [
    {
      id: 'activity',
      titleKey: 'account.navigation.activity',
      links: [
        {
          id: 'dashboard',
          labelKey: 'accountDashboard.title',
          route: '/account/dashboard',
          iconSrc: `${ICONS}/nav-dashboard.svg`,
        },
        {
          id: 'appointments',
          labelKey: 'appointments.title',
          route: '/account/appointments',
          iconSrc: `${ICONS}/nav-appointments.svg`,
        },
        {
          id: 'reviews',
          labelKey: 'mesAvis.title',
          route: '/account/reviews',
          iconSrc: `${ICONS}/nav-reviews.svg`,
        },
      ],
    },
    {
      id: 'project',
      titleKey: 'account.navigation.project',
      links: [
        {
          id: 'favorites',
          labelKey: 'myFavorites.title',
          route: '/account/favorites',
          iconSrc: 'icons/property-detail/favorite.svg',
          count: favoritesCount,
        },
        {
          id: 'cases',
          labelKey: 'account.navigation.cases',
          route: null,
          iconSrc: 'icons/notary-case-information/notarial-case.svg',
        },
        {
          id: 'properties',
          labelKey: 'myProperties.title',
          route: '/account/properties',
          iconSrc: `${ICONS}/nav-listings.svg`,
          exact: false,
        },
        {
          id: 'simulator',
          labelKey: 'account.navigation.simulator',
          route: '/account/acquisition-simulator',
          iconSrc: 'icons/property-detail/calculator.svg',
        },
      ],
    },
    {
      id: 'account',
      titleKey: 'navbar.account',
      links: [
        {
          id: 'profile',
          labelKey: 'profile.title',
          route: '/account/profile',
          iconSrc: `${ICONS}/nav-profile.svg`,
          exact: false,
        },
        ...(!professional
          ? [
              {
                id: 'subscription',
                labelKey: 'agencyManagement.subscription.title',
                route: '/account/subscription',
                iconSrc: `${ICONS}/nav-subscription.svg`,
              },
            ]
          : []),
      ],
    },
  ];
}
