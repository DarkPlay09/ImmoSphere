import { describe, expect, it } from 'vitest';

import {
  associationStatusTone,
  fullPersonName,
  notaryDashboardStatCards,
} from './notary-dashboard-view';

describe('Notary dashboard view', () => {
  // ==========================================
  // CARTES STATISTIQUES
  // ==========================================

  describe('notaryDashboardStatCards', () => {
    it('should return three statistic cards', () => {
      const cards = notaryDashboardStatCards(null);

      expect(cards).toHaveLength(3);
    });

    it('should preserve the expected card order', () => {
      const cards = notaryDashboardStatCards(null);

      expect(cards.map((card) => card.id)).toEqual([
        'pendingRequests',
        'clients',
        'availableDocuments',
      ]);
    });

    it('should preserve unavailable values', () => {
      const cards = notaryDashboardStatCards(null);

      expect(cards.map((card) => card.value)).toEqual([null, null, null]);
    });

    it('should display the provided counts', () => {
      const cards = notaryDashboardStatCards({
        pendingRequests: 4,

        clients: 12,

        availableDocuments: 32,
      });

      expect(cards.map((card) => card.value)).toEqual([4, 12, 32]);
    });

    it('should preserve actual zero values', () => {
      const cards = notaryDashboardStatCards({
        pendingRequests: 0,

        clients: 0,

        availableDocuments: 0,
      });

      expect(cards.map((card) => card.value)).toEqual([0, 0, 0]);
    });
  });

  // ==========================================
  // STATUTS D'ASSOCIATION
  // ==========================================

  describe('associationStatusTone', () => {
    it('should use warning for pending requests', () => {
      expect(associationStatusTone('pending')).toBe('warning');
    });

    it('should use success for accepted requests', () => {
      expect(associationStatusTone('accepted')).toBe('success');
    });

    it('should use danger for refused requests', () => {
      expect(associationStatusTone('refused')).toBe('danger');
    });

    it('should use neutral for expired requests', () => {
      expect(associationStatusTone('expired')).toBe('neutral');
    });

    it('should use neutral for replaced associations', () => {
      expect(associationStatusTone('replaced')).toBe('neutral');
    });
  });

  // ==========================================
  // FORMATAGE DES NOMS
  // ==========================================

  describe('fullPersonName', () => {
    it('should combine first and last names', () => {
      expect(fullPersonName('Jean', 'Dupont')).toBe('Jean Dupont');
    });

    it('should remove unnecessary spaces', () => {
      expect(fullPersonName(' Jean ', ' Dupont ')).toBe('Jean Dupont');
    });

    it('should handle missing name values', () => {
      expect(fullPersonName('', 'Dupont')).toBe('Dupont');

      expect(fullPersonName('', '')).toBe('');
    });
  });
});
