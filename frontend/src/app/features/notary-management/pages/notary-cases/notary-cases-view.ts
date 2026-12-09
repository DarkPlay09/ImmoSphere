import type {
  NotaryCaseCounts,
  NotaryCaseFilters,
  NotaryCaseListItem,
  NotaryCaseListProperty,
  NotaryCaseSort,
} from '../../models/notary-cases.model';

import { normalizeNotarySearch } from '../../utils/notary-search.util';

// ==========================================
// CONFIGURATION
// ==========================================

export const NOTARY_CASES_KEYS = 'notaryManagement.cases';

export const NOTARY_CASES_ICONS = 'icons/notary-cases';

export const NOTARY_CASES_PAGE_SIZE = 6;

export const NOTARY_CASES_DEFAULT_SORT: NotaryCaseSort = 'recent';

export const NOTARY_CASE_TRANSACTION_OPTIONS = ['all', 'purchase', 'rental', 'other'] as const;

export const NOTARY_CASE_DOCUMENT_OPTIONS = ['all', 'available', 'empty'] as const;

export const NOTARY_CASE_SORT_OPTIONS = [
  'recent',
  'oldest',
  'reference-asc',
  'reference-desc',
] as const;

// ==========================================
// CARTES STATISTIQUES
// ==========================================

const STAT_CARDS = [
  {
    id: 'accessibleCases',

    iconSrc: `${NOTARY_CASES_ICONS}/stat-cases.svg`,
  },
  {
    id: 'associatedClients',

    iconSrc: `${NOTARY_CASES_ICONS}/stat-clients.svg`,
  },
  {
    id: 'availableDocuments',

    iconSrc: `${NOTARY_CASES_ICONS}/stat-documents.svg`,
  },
] as const;

export function notaryCaseStatCards(counts: NotaryCaseCounts | null) {
  return STAT_CARDS.map((card) => ({
    ...card,

    labelKey: `${NOTARY_CASES_KEYS}.stats.${card.id}`,

    value: counts?.[card.id] ?? null,

    tone: 'warning' as const,
  }));
}

// ==========================================
// LOCALISATION DU BIEN
// ==========================================

export function casePropertyLocation(property: NotaryCaseListProperty): string {
  const city = [property.city, property.postalCode].filter(Boolean).join(' ');

  return [city, property.locationLabel].filter(Boolean).join(' · ') || '—';
}

// ==========================================
// DOSSIERS ACCESSIBLES
// ==========================================

export function accessibleNotaryCases(cases: readonly NotaryCaseListItem[]): NotaryCaseListItem[] {
  return cases.filter((item) => item.associationStatus === 'accepted');
}

// ==========================================
// RECHERCHE MULTICRITÈRE
// ==========================================

function caseSearchText(item: NotaryCaseListItem): string {
  return normalizeNotarySearch(
    [
      item.reference,

      item.client.firstName,

      item.client.lastName,

      item.property.title,

      item.property.city,

      item.property.postalCode,

      item.property.locationLabel,
    ]
      .filter(Boolean)
      .join(' '),
  );
}

// ==========================================
// FILTRAGE DES DOSSIERS
// ==========================================

export function filterNotaryCases(
  cases: readonly NotaryCaseListItem[],

  filters: NotaryCaseFilters,
): NotaryCaseListItem[] {
  const terms = normalizeNotarySearch(filters.search).split(' ').filter(Boolean);

  return accessibleNotaryCases(cases).filter((item) => {
    if (filters.transaction !== 'all' && item.transactionType !== filters.transaction) {
      return false;
    }

    if (
      filters.documents === 'available' &&
      (item.documentCount === null || item.documentCount <= 0)
    ) {
      return false;
    }

    if (filters.documents === 'empty' && item.documentCount !== 0) {
      return false;
    }

    const text = caseSearchText(item);

    return terms.every((term) => text.includes(term));
  });
}

// ==========================================
// COMPARAISON DES DATES
// ==========================================

function timestamp(value: string | null): number | null {
  if (!value) {
    return null;
  }

  const result = Date.parse(value);

  return Number.isFinite(result) ? result : null;
}

function compareDates(
  first: string | null,

  second: string | null,

  descending: boolean,
): number {
  const a = timestamp(first);

  const b = timestamp(second);

  if (a === null && b === null) {
    return 0;
  }

  if (a === null) {
    return 1;
  }

  if (b === null) {
    return -1;
  }

  return descending ? b - a : a - b;
}

// ==========================================
// TRI DES DOSSIERS
// ==========================================

export function sortNotaryCases(
  cases: readonly NotaryCaseListItem[],

  sort: NotaryCaseSort,
): NotaryCaseListItem[] {
  const collator = new Intl.Collator('fr-BE', {
    numeric: true,

    sensitivity: 'base',
  });

  const compareReferences = (
    first: NotaryCaseListItem,

    second: NotaryCaseListItem,
  ): number =>
    collator.compare(
      first.reference ?? '',

      second.reference ?? '',
    );

  return [...cases].sort((first, second) => {
    let comparison: number;

    switch (sort) {
      case 'oldest':
        comparison = compareDates(
          first.validatedAt,

          second.validatedAt,

          false,
        );

        break;

      case 'reference-asc':
        comparison = compareReferences(
          first,

          second,
        );

        break;

      case 'reference-desc':
        comparison = -compareReferences(
          first,

          second,
        );

        break;

      default:
        comparison = compareDates(
          first.validatedAt,

          second.validatedAt,

          true,
        );

        break;
    }

    return comparison || compareReferences(first, second) || first.id.localeCompare(second.id);
  });
}
