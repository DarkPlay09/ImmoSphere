import type { ManagementSidebarSection } from '../management/models/management-sidebar.model';

const ICONS = 'icons/notary-management';

export const NOTARY_MANAGEMENT_ROOT = '/notary';

export const NOTARY_MANAGEMENT_SECTIONS: readonly ManagementSidebarSection[] = [
  {
    id: 'main',
    titleKey: 'notaryManagement.navigation.main',
    links: [
      {
        id: 'dashboard',
        labelKey: 'notaryManagement.navigation.dashboard',
        route: NOTARY_MANAGEMENT_ROOT,
        iconSrc: `${ICONS}/nav-dashboard.svg`,
        exact: true,
      },
      {
        id: 'requests',
        labelKey: 'notaryManagement.navigation.requests',
        route: `${NOTARY_MANAGEMENT_ROOT}/requests`,
        iconSrc: `${ICONS}/nav-requests.svg`,
        exact: false,
      },
      {
        id: 'clients',
        labelKey: 'notaryManagement.navigation.clients',
        route: `${NOTARY_MANAGEMENT_ROOT}/clients`,
        iconSrc: `${ICONS}/nav-clients.svg`,
        exact: false,
      },
      {
        id: 'cases',
        labelKey: 'notaryManagement.navigation.cases',
        route: `${NOTARY_MANAGEMENT_ROOT}/cases`,
        iconSrc: `${ICONS}/nav-cases.svg`,
        exact: false,
      },
    ],
  },
  {
    id: 'account',
    titleKey: 'notaryManagement.navigation.account',
    links: [
      {
        id: 'subscription',
        labelKey: 'notaryManagement.navigation.subscription',
        route: null,
        iconSrc: `${ICONS}/nav-subscription.svg`,
      },
      {
        id: 'profile',
        labelKey: 'notaryManagement.navigation.profile',
        route: '/account/profile',
        iconSrc: `${ICONS}/nav-profile.svg`,
      },
    ],
  },
];
