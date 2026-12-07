import type { NotaryAssociationStatus } from '../../models/notary-request.model';

import type {
  NotaryRequestCounts,
  NotaryRequestFilter,
  NotaryRequestListItem,
} from '../../models/notary-requests.model';

import type { UiTone } from '../../../../shared/ui/ui-tone.model';

// ==========================================
// CONFIGURATION
// ==========================================

export const NOTARY_REQUESTS_KEYS = 'notaryManagement.requests';

// ==========================================
// CARTES STATISTIQUES
// ==========================================

export interface NotaryRequestStatCard {
  id: keyof NotaryRequestCounts;

  labelKey: string;

  detailKey: string;

  value: number | null;

  tone: UiTone;

  iconSrc: string;
}

type StatCardDefinition = Omit<NotaryRequestStatCard, 'value'>;

const STAT_CARDS: readonly StatCardDefinition[] = [
  {
    id: 'pending',

    labelKey: `${NOTARY_REQUESTS_KEYS}.stats.pending`,

    detailKey: `${NOTARY_REQUESTS_KEYS}.stats.pendingDescription`,

    tone: 'warning',

    iconSrc: 'icons/notary-requests/stat-pending.svg',
  },
  {
    id: 'accepted',

    labelKey: `${NOTARY_REQUESTS_KEYS}.stats.accepted`,

    detailKey: `${NOTARY_REQUESTS_KEYS}.stats.acceptedDescription`,

    tone: 'primary',

    iconSrc: 'icons/notary-requests/stat-accepted.svg',
  },
  {
    id: 'refused',

    labelKey: `${NOTARY_REQUESTS_KEYS}.stats.refused`,

    detailKey: `${NOTARY_REQUESTS_KEYS}.stats.refusedDescription`,

    tone: 'neutral',

    iconSrc: 'icons/notary-requests/stat-refused.svg',
  },
];

export function notaryRequestStatCards(
  counts: NotaryRequestCounts | null,
): NotaryRequestStatCard[] {
  return STAT_CARDS.map((card) => ({
    ...card,

    value: counts?.[card.id] ?? null,
  }));
}

// ==========================================
// ONGLETS DE FILTRAGE
// ==========================================

export interface NotaryRequestTab {
  id: NotaryRequestFilter;

  labelKey: string;

  count: number | null;
}

export function notaryRequestTabs(counts: NotaryRequestCounts | null): NotaryRequestTab[] {
  return [
    {
      id: 'all',

      labelKey: `${NOTARY_REQUESTS_KEYS}.filters.all`,

      count: null,
    },
    {
      id: 'pending',

      labelKey: `${NOTARY_REQUESTS_KEYS}.filters.pending`,

      count: counts?.pending ?? null,
    },
    {
      id: 'accepted',

      labelKey: `${NOTARY_REQUESTS_KEYS}.filters.accepted`,

      count: null,
    },
    {
      id: 'refused',

      labelKey: `${NOTARY_REQUESTS_KEYS}.filters.refused`,

      count: null,
    },
  ];
}

// ==========================================
// NORMALISATION DE LA RECHERCHE
// ==========================================

export function normalizeRequestSearch(value: string): string {
  return value
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLowerCase()
    .trim()
    .replace(/\s+/g, ' ');
}

// ==========================================
// CHAMPS DE RECHERCHE
// ==========================================

function requestSearchText(request: NotaryRequestListItem): string {
  return normalizeRequestSearch(
    [
      request.reference,

      request.client.firstName,

      request.client.lastName,

      request.property.reference,

      request.property.title,

      request.property.city,

      request.property.postalCode,

      request.property.locationLabel,
    ]
      .filter(Boolean)
      .join(' '),
  );
}

// ==========================================
// FILTRAGE DES DEMANDES
// ==========================================

export function filterNotaryRequests(
  requests: readonly NotaryRequestListItem[],

  status: NotaryRequestFilter,

  search: string,
): NotaryRequestListItem[] {
  const normalizedSearch = normalizeRequestSearch(search);

  const terms = normalizedSearch.split(' ').filter(Boolean);

  return requests.filter((request) => {
    const matchesStatus = status === 'all' || request.status === status;

    if (!matchesStatus) {
      return false;
    }

    if (terms.length === 0) {
      return true;
    }

    const searchableText = requestSearchText(request);

    return terms.every((term) => searchableText.includes(term));
  });
}

// ==========================================
// ACTIONS AUTORISÉES PAR LE STATUT
// ==========================================

export function canProcessNotaryRequest(status: NotaryAssociationStatus): boolean {
  return status === 'pending';
}
