import { describe, expect, it } from 'vitest';

import type { NotaryClientListItem } from '../../models/notary-clients.model';

import {
  notaryClientStatCards,
  filterNotaryClients,
  sortNotaryClients,
  paginateNotaryClients,
  formatClientAssociationDate,
} from './notary-clients-view';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const CLIENT: NotaryClientListItem = {
  id: 'client-test-1',

  firstName: 'Éric',

  lastName: 'Dupont',

  avatarUrl: null,

  email: 'eric@example.com',

  phone: null,

  city: 'Liège',

  associatedCaseCount: 2,

  associatedAt: '2026-10-14T10:00:00Z',
};

const CLIENTS: readonly NotaryClientListItem[] = [
  CLIENT,

  {
    ...CLIENT,

    id: 'client-test-2',

    firstName: 'Marie',

    lastName: 'Bernard',

    email: 'marie@example.com',

    city: 'Namur',

    associatedAt: '2026-09-10T10:00:00Z',
  },

  {
    ...CLIENT,

    id: 'client-test-3',

    firstName: 'Thomas',

    lastName: 'Martin',

    email: null,

    city: null,

    associatedAt: null,
  },
];

describe('Notary clients view', () => {
  // ==========================================
  // STATISTIQUES
  // ==========================================

  describe('notaryClientStatCards', () => {
    it('should return three statistic cards', () => {
      expect(notaryClientStatCards(null)).toHaveLength(3);
    });

    it('should preserve unavailable values', () => {
      const cards = notaryClientStatCards(null);

      expect(cards.map((card) => card.value)).toEqual([null, null, null]);
    });

    it('should preserve actual zero values', () => {
      const cards = notaryClientStatCards({
        associatedClients: 0,

        accessibleCases: 0,

        pendingRequests: 0,
      });

      expect(cards.map((card) => card.value)).toEqual([0, 0, 0]);
    });

    it('should preserve the expected statistic order', () => {
      const cards = notaryClientStatCards({
        associatedClients: 9,

        accessibleCases: 12,

        pendingRequests: 3,
      });

      expect(cards.map((card) => card.value)).toEqual([9, 12, 3]);
    });
  });

  // ==========================================
  // RECHERCHE
  // ==========================================

  describe('filterNotaryClients', () => {
    it('should return all clients without a search', () => {
      expect(filterNotaryClients(CLIENTS, '')).toHaveLength(3);
    });

    it('should search by last name', () => {
      expect(filterNotaryClients(CLIENTS, 'dupont')[0]?.id).toBe(CLIENT.id);
    });

    it('should ignore accents and case', () => {
      expect(filterNotaryClients(CLIENTS, 'ERIC')).toHaveLength(1);
    });

    it('should search by email', () => {
      expect(filterNotaryClients(CLIENTS, 'marie@example.com')).toHaveLength(1);
    });

    it('should search by city', () => {
      expect(filterNotaryClients(CLIENTS, 'liege')).toHaveLength(1);
    });

    it('should combine search terms', () => {
      expect(filterNotaryClients(CLIENTS, 'dupont liege')).toHaveLength(1);
    });

    it('should handle missing contact details', () => {
      expect(filterNotaryClients(CLIENTS, 'thomas')).toHaveLength(1);
    });

    it('should handle searches without results', () => {
      expect(filterNotaryClients(CLIENTS, 'unknown-value')).toEqual([]);
    });
  });

  // ==========================================
  // TRI
  // ==========================================

  describe('sortNotaryClients', () => {
    it('should sort by most recent association', () => {
      const clients = sortNotaryClients(CLIENTS, 'recent');

      expect(clients.map((client) => client.id)).toEqual([
        'client-test-1',
        'client-test-2',
        'client-test-3',
      ]);
    });

    it('should sort by oldest association', () => {
      const clients = sortNotaryClients(CLIENTS, 'oldest');

      expect(clients.map((client) => client.id)).toEqual([
        'client-test-2',
        'client-test-1',
        'client-test-3',
      ]);
    });

    it('should sort by name ascending', () => {
      const clients = sortNotaryClients(CLIENTS, 'name-asc');

      expect(clients.map((client) => client.lastName)).toEqual(['Bernard', 'Dupont', 'Martin']);
    });

    it('should sort by name descending', () => {
      const clients = sortNotaryClients(CLIENTS, 'name-desc');

      expect(clients.map((client) => client.lastName)).toEqual(['Martin', 'Dupont', 'Bernard']);
    });

    it('should not mutate the original list', () => {
      const originalIds = CLIENTS.map((client) => client.id);

      sortNotaryClients(CLIENTS, 'name-asc');

      expect(CLIENTS.map((client) => client.id)).toEqual(originalIds);
    });

    it('should place invalid association dates last', () => {
      const clients = sortNotaryClients(
        [
          {
            ...CLIENT,

            id: 'invalid-date-client',

            associatedAt: 'invalid-date',
          },

          CLIENT,
        ],

        'recent',
      );

      expect(clients[0]?.id).toBe(CLIENT.id);
    });
  });

  // ==========================================
  // PAGINATION
  // ==========================================

  describe('paginateNotaryClients', () => {
    const clients = Array.from(
      { length: 17 },

      (_, index) => ({
        ...CLIENT,

        id: `test-client-${index + 1}`,
      }),
    );

    it('should display eight clients by default', () => {
      const page = paginateNotaryClients(clients, 1);

      expect(page.items).toHaveLength(8);

      expect(page.pageCount).toBe(3);

      expect(page.totalItems).toBe(17);
    });

    it('should return the correct second page', () => {
      const page = paginateNotaryClients(clients, 2);

      expect(page.items).toHaveLength(8);

      expect(page.firstItem).toBe(9);

      expect(page.lastItem).toBe(16);
    });

    it('should handle an incomplete last page', () => {
      const page = paginateNotaryClients(clients, 3);

      expect(page.items).toHaveLength(1);

      expect(page.firstItem).toBe(17);

      expect(page.lastItem).toBe(17);
    });

    it('should clamp pages above the page count', () => {
      expect(paginateNotaryClients(clients, 99).page).toBe(3);
    });

    it('should reject pages below one', () => {
      expect(paginateNotaryClients(clients, -2).page).toBe(1);
    });

    it('should handle an empty list', () => {
      const page = paginateNotaryClients([], 1);

      expect(page.items).toEqual([]);

      expect(page.pageCount).toBe(0);

      expect(page.totalItems).toBe(0);

      expect(page.firstItem).toBe(0);

      expect(page.lastItem).toBe(0);
    });

    it('should support a custom page size', () => {
      const page = paginateNotaryClients(clients, 1, 5);

      expect(page.items).toHaveLength(5);

      expect(page.pageCount).toBe(4);
    });

    it('should handle an invalid page size', () => {
      const page = paginateNotaryClients(clients, 1, 0);

      expect(page.pageSize).toBe(8);
    });

    it('should handle an invalid requested page', () => {
      expect(paginateNotaryClients(clients, Number.NaN).page).toBe(1);
    });
  });

  // ==========================================
  // FORMATAGE DES DATES
  // ==========================================

  describe('formatClientAssociationDate', () => {
    it('should format an association date', () => {
      expect(
        formatClientAssociationDate(
          '2026-10-14T10:00:00Z',

          'en-GB',
        ),
      ).toBe('14 Oct 2026');
    });

    it('should handle an unavailable date', () => {
      expect(
        formatClientAssociationDate(
          null,

          'fr-BE',
        ),
      ).toBe('—');
    });

    it('should handle an invalid date', () => {
      expect(
        formatClientAssociationDate(
          'invalid-date',

          'fr-BE',
        ),
      ).toBe('—');
    });
  });
});
