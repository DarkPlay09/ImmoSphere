import { describe, expect, it } from 'vitest';

import type { NotaryCaseListItem, NotaryCaseFilters } from '../../models/notary-cases.model';

import { paginateNotaryItems } from '../../utils/notary-pagination.util';

import {
  notaryCaseStatCards,
  accessibleNotaryCases,
  casePropertyLocation,
  filterNotaryCases,
  sortNotaryCases,
  NOTARY_CASES_PAGE_SIZE,
} from './notary-cases-view';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const CASE: NotaryCaseListItem = {
  id: 'case-test-1',

  reference: 'DOS-TEST-001',

  associationStatus: 'accepted',

  transactionType: 'purchase',

  documentCount: 3,

  validatedAt: '2026-10-14T10:00:00Z',

  client: {
    id: 'client-test-1',

    firstName: 'Éric',

    lastName: 'Dupont',

    avatarUrl: null,
  },

  property: {
    title: 'Appartement',

    city: 'Liège',

    postalCode: '4000',

    locationLabel: 'Centre',
  },
};

const CASES: readonly NotaryCaseListItem[] = [
  CASE,

  {
    ...CASE,

    id: 'case-test-2',

    reference: 'DOS-TEST-002',

    transactionType: 'rental',

    documentCount: 0,

    validatedAt: '2026-09-10T10:00:00Z',

    property: {
      ...CASE.property,

      city: 'Namur',

      postalCode: '5000',
    },
  },

  {
    ...CASE,

    id: 'case-test-3',

    reference: 'DOS-TEST-003',

    documentCount: null,

    validatedAt: null,
  },

  {
    ...CASE,

    id: 'case-test-4',

    reference: 'DOS-TEST-004',

    associationStatus: 'pending',
  },
];

const DEFAULT_FILTERS: NotaryCaseFilters = {
  search: '',

  transaction: 'all',

  documents: 'all',
};

describe('Notary cases view', () => {
  // ==========================================
  // STATISTIQUES
  // ==========================================

  describe('notaryCaseStatCards', () => {
    it('should return three statistic cards', () => {
      expect(notaryCaseStatCards(null)).toHaveLength(3);
    });

    it('should preserve unavailable values', () => {
      expect(notaryCaseStatCards(null).map((card) => card.value)).toEqual([null, null, null]);
    });

    it('should preserve actual zero values', () => {
      expect(
        notaryCaseStatCards({
          accessibleCases: 0,

          associatedClients: 0,

          availableDocuments: 0,
        }).map((card) => card.value),
      ).toEqual([0, 0, 0]);
    });
  });

  // ==========================================
  // ASSOCIATIONS
  // ==========================================

  it('should only return accepted cases', () => {
    expect(accessibleNotaryCases(CASES)).toHaveLength(3);
  });

  // ==========================================
  // LOCALISATION
  // ==========================================

  it('should format the property location', () => {
    expect(casePropertyLocation(CASE.property)).toBe('Liège 4000 · Centre');
  });

  it('should handle missing location information', () => {
    expect(
      casePropertyLocation({
        title: 'Property',

        city: null,

        postalCode: null,

        locationLabel: null,
      }),
    ).toBe('—');
  });

  // ==========================================
  // RECHERCHE ET FILTRES
  // ==========================================

  describe('filterNotaryCases', () => {
    it('should search by reference', () => {
      expect(
        filterNotaryCases(CASES, {
          ...DEFAULT_FILTERS,

          search: 'dos-test-001',
        }),
      ).toHaveLength(1);
    });

    it('should search without accents or case sensitivity', () => {
      expect(
        filterNotaryCases(CASES, {
          ...DEFAULT_FILTERS,

          search: 'ERIC LIEGE',
        }),
      ).toHaveLength(2);
    });

    it('should filter by transaction type', () => {
      expect(
        filterNotaryCases(CASES, {
          ...DEFAULT_FILTERS,

          transaction: 'rental',
        })[0]?.id,
      ).toBe('case-test-2');
    });

    it('should filter cases with documents', () => {
      expect(
        filterNotaryCases(CASES, {
          ...DEFAULT_FILTERS,

          documents: 'available',
        }),
      ).toHaveLength(1);
    });

    it('should distinguish missing counts from zero documents', () => {
      const result = filterNotaryCases(CASES, {
        ...DEFAULT_FILTERS,

        documents: 'empty',
      });

      expect(result).toHaveLength(1);

      expect(result[0]?.documentCount).toBe(0);
    });

    it('should combine all filters', () => {
      expect(
        filterNotaryCases(CASES, {
          search: 'liege',

          transaction: 'purchase',

          documents: 'available',
        }),
      ).toEqual([CASE]);
    });

    it('should return no results for incompatible filters', () => {
      expect(
        filterNotaryCases(CASES, {
          search: 'namur',

          transaction: 'purchase',

          documents: 'available',
        }),
      ).toEqual([]);
    });
  });

  // ==========================================
  // TRI
  // ==========================================

  describe('sortNotaryCases', () => {
    const cases = accessibleNotaryCases(CASES);

    it('should sort by most recent validation date', () => {
      expect(sortNotaryCases(cases, 'recent').map((item) => item.id)).toEqual([
        'case-test-1',
        'case-test-2',
        'case-test-3',
      ]);
    });

    it('should sort by oldest validation date', () => {
      expect(sortNotaryCases(cases, 'oldest').map((item) => item.id)).toEqual([
        'case-test-2',
        'case-test-1',
        'case-test-3',
      ]);
    });

    it('should sort by reference descending', () => {
      expect(sortNotaryCases(cases, 'reference-desc').map((item) => item.reference)).toEqual([
        'DOS-TEST-003',
        'DOS-TEST-002',
        'DOS-TEST-001',
      ]);
    });

    it('should not mutate the original list', () => {
      const before = [...cases];

      sortNotaryCases(cases, 'reference-desc');

      expect(cases).toEqual(before);
    });
  });

  // ==========================================
  // PAGINATION
  // ==========================================

  describe('pagination', () => {
    const cases = Array.from(
      { length: 13 },

      (_, index) => ({
        ...CASE,

        id: `test-case-${index + 1}`,
      }),
    );

    it('should display six cases per page', () => {
      const page = paginateNotaryItems(
        cases,

        1,

        NOTARY_CASES_PAGE_SIZE,
      );

      expect(page.items).toHaveLength(6);

      expect(page.pageCount).toBe(3);
    });

    it('should display the correct second page', () => {
      const page = paginateNotaryItems(
        cases,

        2,

        NOTARY_CASES_PAGE_SIZE,
      );

      expect(page.firstItem).toBe(7);

      expect(page.lastItem).toBe(12);
    });

    it('should handle an incomplete last page', () => {
      const page = paginateNotaryItems(
        cases,

        3,

        NOTARY_CASES_PAGE_SIZE,
      );

      expect(page.items).toHaveLength(1);

      expect(page.lastItem).toBe(13);
    });

    it('should clamp an invalid page', () => {
      expect(
        paginateNotaryItems(
          cases,

          99,

          NOTARY_CASES_PAGE_SIZE,
        ).page,
      ).toBe(3);
    });

    it('should handle an empty list', () => {
      const page = paginateNotaryItems(
        [],

        1,

        NOTARY_CASES_PAGE_SIZE,
      );

      expect(page.items).toEqual([]);

      expect(page.totalItems).toBe(0);

      expect(page.pageCount).toBe(0);
    });
  });
});
