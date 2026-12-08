import { describe, expect, it } from 'vitest';

import type { NotaryRequestListItem } from '../../models/notary-requests.model';

import type { NotaryAssociationStatus } from '../../models/notary-request.model';

import {
  notaryRequestStatCards,
  notaryRequestTabs,
  normalizeRequestSearch,
  filterNotaryRequests,
  canProcessNotaryRequest,
} from './notary-requests-view';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const REQUEST: NotaryRequestListItem = {
  id: 'request-test',

  reference: 'DEM-TEST-001',

  status: 'pending',

  transactionType: 'purchase',

  receivedAt: '2026-12-07T10:00:00Z',

  client: {
    id: 'client-test',

    firstName: 'Jean',

    lastName: 'Dupont',

    avatarUrl: null,
  },

  property: {
    id: 'property-test',

    reference: 'LG-TEST-001',

    title: 'Appartement de test',

    city: 'Liège',

    postalCode: '4000',

    locationLabel: null,

    imageUrl: null,

    price: null,

    peb: null,
  },
};

const REQUESTS: readonly NotaryRequestListItem[] = [
  REQUEST,

  {
    ...REQUEST,

    id: 'request-test-2',

    reference: 'DEM-TEST-002',

    status: 'accepted',

    client: {
      ...REQUEST.client,

      id: 'client-test-2',

      firstName: 'Marie',

      lastName: 'Martin',
    },
  },

  {
    ...REQUEST,

    id: 'request-test-3',

    reference: 'DEM-TEST-003',

    status: 'refused',
  },

  {
    ...REQUEST,

    id: 'request-test-4',

    reference: 'DEM-TEST-004',

    status: 'expired',
  },

  {
    ...REQUEST,

    id: 'request-test-5',

    reference: 'DEM-TEST-005',

    status: 'replaced',
  },
];

describe('Notary requests view', () => {
  // ==========================================
  // STATISTIQUES
  // ==========================================

  describe('notaryRequestStatCards', () => {
    it('should return three statistic cards', () => {
      expect(notaryRequestStatCards(null)).toHaveLength(3);
    });

    it('should preserve unavailable values', () => {
      const cards = notaryRequestStatCards(null);

      expect(cards.map((card) => card.value)).toEqual([null, null, null]);
    });

    it('should preserve actual zero values', () => {
      const cards = notaryRequestStatCards({
        pending: 0,

        accepted: 0,

        refused: 0,
      });

      expect(cards.map((card) => card.value)).toEqual([0, 0, 0]);
    });

    it('should display counts in the expected order', () => {
      const cards = notaryRequestStatCards({
        pending: 3,

        accepted: 12,

        refused: 2,
      });

      expect(cards.map((card) => card.value)).toEqual([3, 12, 2]);
    });
  });

  // ==========================================
  // ONGLETS
  // ==========================================

  describe('notaryRequestTabs', () => {
    it('should return the four expected filters', () => {
      expect(notaryRequestTabs(null).map((tab) => tab.id)).toEqual([
        'all',
        'pending',
        'accepted',
        'refused',
      ]);
    });

    it('should display the pending request count', () => {
      const tabs = notaryRequestTabs({
        pending: 5,

        accepted: 12,

        refused: 2,
      });

      expect(tabs.find((tab) => tab.id === 'pending')?.count).toBe(5);
    });
  });

  // ==========================================
  // NORMALISATION
  // ==========================================

  describe('normalizeRequestSearch', () => {
    it('should ignore accents and case', () => {
      expect(normalizeRequestSearch('LIÈGE')).toBe('liege');
    });

    it('should normalize unnecessary spaces', () => {
      expect(normalizeRequestSearch('  Jean   Dupont  ')).toBe('jean dupont');
    });
  });

  // ==========================================
  // FILTRAGE PAR STATUT
  // ==========================================

  describe('filterNotaryRequests', () => {
    it('should return all requests with no filter', () => {
      expect(filterNotaryRequests(REQUESTS, 'all', '')).toHaveLength(5);
    });

    it('should filter pending requests', () => {
      const result = filterNotaryRequests(REQUESTS, 'pending', '');

      expect(result).toHaveLength(1);

      expect(result[0]?.status).toBe('pending');
    });

    it('should filter accepted requests', () => {
      expect(filterNotaryRequests(REQUESTS, 'accepted', '')[0]?.status).toBe('accepted');
    });

    it('should filter refused requests', () => {
      expect(filterNotaryRequests(REQUESTS, 'refused', '')[0]?.status).toBe('refused');
    });

    // ========================================
    // RECHERCHE TEXTUELLE
    // ========================================

    it('should search by client name', () => {
      const result = filterNotaryRequests(REQUESTS, 'all', 'MARTIN');

      expect(result).toHaveLength(1);
    });

    it('should search by property title', () => {
      expect(filterNotaryRequests(REQUESTS, 'all', 'appartement')).toHaveLength(5);
    });

    it('should search by city without accents', () => {
      expect(filterNotaryRequests(REQUESTS, 'all', 'liege')).toHaveLength(5);
    });

    it('should search by request reference', () => {
      expect(filterNotaryRequests(REQUESTS, 'all', 'DEM-TEST-002')).toHaveLength(1);
    });

    it('should search by property reference', () => {
      expect(filterNotaryRequests(REQUESTS, 'all', 'LG-TEST-001')).toHaveLength(5);
    });

    it('should combine multiple search terms', () => {
      expect(filterNotaryRequests(REQUESTS, 'all', 'martin liege')).toHaveLength(1);
    });

    it('should combine search and status', () => {
      expect(filterNotaryRequests(REQUESTS, 'pending', 'martin')).toHaveLength(0);
    });

    it('should handle searches without results', () => {
      expect(filterNotaryRequests(REQUESTS, 'all', 'unknown-value')).toEqual([]);
    });

    it('should handle an empty list', () => {
      expect(filterNotaryRequests([], 'all', '')).toEqual([]);
    });
  });

  // ==========================================
  // TRAITEMENT DES DEMANDES
  // ==========================================

  describe('canProcessNotaryRequest', () => {
    it('should allow pending requests', () => {
      expect(canProcessNotaryRequest('pending')).toBe(true);
    });

    const processedStatuses: NotaryAssociationStatus[] = [
      'accepted',

      'refused',

      'expired',

      'replaced',
    ];

    it.each(processedStatuses)(
      'should prevent processing a %s request',

      (status) => {
        expect(canProcessNotaryRequest(status)).toBe(false);
      },
    );
  });
});
