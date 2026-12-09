import type {
  NotaryClientCounts,
  NotaryClientListItem,
  NotaryClientSort,
  NotaryClientsPage,
} from '../../models/notary-clients.model';

import type { UiTone } from '../../../../shared/ui/ui-tone.model';

import { normalizeNotarySearch } from '../../utils/notary-search.util';

import { paginateNotaryItems } from '../../utils/notary-pagination.util';

// ==========================================
// CONFIGURATION
// ==========================================

export const NOTARY_CLIENTS_KEYS = 'notaryManagement.clients';

export const NOTARY_CLIENTS_PAGE_SIZE = 8;

export const NOTARY_CLIENTS_DEFAULT_SORT: NotaryClientSort = 'recent';

// ==========================================
// CARTES STATISTIQUES
// ==========================================

export interface NotaryClientStatCard {
  id: keyof NotaryClientCounts;

  labelKey: string;

  detailKey: string;

  value: number | null;

  tone: UiTone;

  iconSrc: string;
}

type StatCardDefinition = Omit<NotaryClientStatCard, 'value'>;

const STAT_CARDS: readonly StatCardDefinition[] = [
  {
    id: 'associatedClients',

    labelKey: `${NOTARY_CLIENTS_KEYS}.stats.associatedClients`,

    detailKey: `${NOTARY_CLIENTS_KEYS}.stats.associatedClientsDescription`,

    tone: 'neutral',

    iconSrc: 'icons/notary-clients/stat-clients.svg',
  },
  {
    id: 'accessibleCases',

    labelKey: `${NOTARY_CLIENTS_KEYS}.stats.accessibleCases`,

    detailKey: `${NOTARY_CLIENTS_KEYS}.stats.accessibleCasesDescription`,

    tone: 'warning',

    iconSrc: 'icons/notary-clients/stat-cases.svg',
  },
  {
    id: 'pendingRequests',

    labelKey: `${NOTARY_CLIENTS_KEYS}.stats.pendingRequests`,

    detailKey: `${NOTARY_CLIENTS_KEYS}.stats.pendingRequestsDescription`,

    tone: 'primary',

    iconSrc: 'icons/notary-clients/stat-requests.svg',
  },
];

export function notaryClientStatCards(counts: NotaryClientCounts | null): NotaryClientStatCard[] {
  return STAT_CARDS.map((card) => ({
    ...card,

    value: counts?.[card.id] ?? null,
  }));
}

// ==========================================
// OPTIONS DE TRI
// ==========================================

export interface NotaryClientSortOption {
  value: NotaryClientSort;

  labelKey: string;
}

export const NOTARY_CLIENT_SORT_OPTIONS: readonly NotaryClientSortOption[] = [
  {
    value: 'recent',

    labelKey: `${NOTARY_CLIENTS_KEYS}.sort.recent`,
  },
  {
    value: 'oldest',

    labelKey: `${NOTARY_CLIENTS_KEYS}.sort.oldest`,
  },
  {
    value: 'name-asc',

    labelKey: `${NOTARY_CLIENTS_KEYS}.sort.nameAscending`,
  },
  {
    value: 'name-desc',

    labelKey: `${NOTARY_CLIENTS_KEYS}.sort.nameDescending`,
  },
];

// ==========================================
// CHAMPS DE RECHERCHE
// ==========================================

function clientSearchText(client: NotaryClientListItem): string {
  return normalizeNotarySearch(
    [client.firstName, client.lastName, client.email, client.city].filter(Boolean).join(' '),
  );
}

// ==========================================
// RECHERCHE DES CLIENTS
// ==========================================

export function filterNotaryClients(
  clients: readonly NotaryClientListItem[],

  search: string,
): NotaryClientListItem[] {
  const terms = normalizeNotarySearch(search).split(' ').filter(Boolean);

  if (terms.length === 0) {
    return [...clients];
  }

  return clients.filter((client) => {
    const searchableText = clientSearchText(client);

    return terms.every((term) => searchableText.includes(term));
  });
}

// ==========================================
// COMPARAISON DES DATES
// ==========================================

function associationTimestamp(value: string | null): number | null {
  if (!value) {
    return null;
  }

  const timestamp = Date.parse(value);

  return Number.isFinite(timestamp) ? timestamp : null;
}

function compareAssociationDates(
  first: NotaryClientListItem,

  second: NotaryClientListItem,

  descending: boolean,
): number {
  const firstDate = associationTimestamp(first.associatedAt);

  const secondDate = associationTimestamp(second.associatedAt);

  if (firstDate === null && secondDate === null) {
    return 0;
  }

  if (firstDate === null) {
    return 1;
  }

  if (secondDate === null) {
    return -1;
  }

  return descending ? secondDate - firstDate : firstDate - secondDate;
}

// ==========================================
// TRI DES CLIENTS
// ==========================================

export function sortNotaryClients(
  clients: readonly NotaryClientListItem[],

  sort: NotaryClientSort,

  locale = 'fr-BE',
): NotaryClientListItem[] {
  const collator = new Intl.Collator(locale, {
    sensitivity: 'base',

    numeric: true,
  });

  const compareNames = (
    first: NotaryClientListItem,

    second: NotaryClientListItem,
  ): number =>
    collator.compare(first.lastName, second.lastName) ||
    collator.compare(first.firstName, second.firstName);

  return [...clients].sort((first, second) => {
    let comparison: number;

    switch (sort) {
      case 'oldest':
        comparison = compareAssociationDates(first, second, false);

        break;

      case 'name-asc':
        comparison = compareNames(first, second);

        break;

      case 'name-desc':
        comparison = -compareNames(first, second);

        break;

      default:
        comparison = compareAssociationDates(first, second, true);

        break;
    }

    return comparison || compareNames(first, second) || first.id.localeCompare(second.id);
  });
}

// ==========================================
// PAGINATION DES CLIENTS
// ==========================================

export function paginateNotaryClients(
  clients: readonly NotaryClientListItem[],

  requestedPage: number,

  pageSize = NOTARY_CLIENTS_PAGE_SIZE,
): NotaryClientsPage {
  return paginateNotaryItems(
    clients,

    requestedPage,

    pageSize,

    NOTARY_CLIENTS_PAGE_SIZE,
  );
}

// ==========================================
// FORMATAGE DE LA DATE D'ASSOCIATION
// ==========================================

export function formatClientAssociationDate(
  value: string | null,

  locale: string,
): string {
  const timestamp = associationTimestamp(value);

  if (timestamp === null) {
    return '—';
  }

  return new Intl.DateTimeFormat(locale, {
    dateStyle: 'medium',

    timeZone: 'Europe/Brussels',
  }).format(timestamp);
}
