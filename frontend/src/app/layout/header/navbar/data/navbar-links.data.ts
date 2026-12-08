import type { NavbarLink } from '../models/navbar-links.model';

export const NAVBAR_LINKS: NavbarLink[] = [
  {
    id: 'buy',
    label: 'Acheter',
    route: '/properties',
    queryParams: { transactionType: 'sale' },
  },
  {
    id: 'rent',
    label: 'Louer',
    route: '/properties',
    queryParams: { transactionType: 'rent' },
  },
  {
    id: 'agencies',
    label: 'Agences',
    route: '/agences',
  },
  {
    id: 'notaries',
    label: 'Notaires',
    route: '/notaires',
  },
  {
    id: 'services',
    label: 'Services',
    route: null,
  },
];
