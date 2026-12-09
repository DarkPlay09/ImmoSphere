import { describe, expect, it } from 'vitest';

import type {
  NotaryCaseDetail,
  NotaryCaseDetailState,
} from '../../models/notary-case-detail.model';

import {
  resolveNotaryCaseTab,
  notaryCaseDetailTabs,
  resolveNotaryCaseDetailState,
} from './notary-case-detail-view';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const CASE: NotaryCaseDetail = {
  id: 'case-test-1',

  reference: 'DOS-TEST-001',

  associationStatus: 'accepted',

  transactionType: 'purchase',

  documentCount: 5,

  partyCount: 3,

  validatedAt: null,

  expectedAgreementDate: null,

  client: {
    id: 'client-test-1',

    firstName: 'Jean',

    lastName: 'Dupont',

    avatarUrl: null,
  },

  property: {
    id: 'property-test-1',

    title: 'Appartement de test',

    city: null,

    postalCode: null,

    locationLabel: null,

    address: null,

    imageUrl: null,

    price: null,

    peb: null,

    floor: null,
  },
};

const LOADED_STATE: NotaryCaseDetailState = {
  status: 'loaded',

  data: CASE,
};

describe('Notary case detail view', () => {
  // ==========================================
  // VALIDATION DES ONGLETS
  // ==========================================

  describe('resolveNotaryCaseTab', () => {
    it('should select information by default', () => {
      expect(resolveNotaryCaseTab(null)).toBe('information');
    });

    it('should select the parties tab', () => {
      expect(resolveNotaryCaseTab('parties')).toBe('parties');
    });

    it('should select the documents tab', () => {
      expect(resolveNotaryCaseTab('documents')).toBe('documents');
    });

    it('should reject unknown tabs', () => {
      expect(resolveNotaryCaseTab('unknown')).toBe('information');
    });
  });

  // ==========================================
  // COMPTEURS DES ONGLETS
  // ==========================================

  describe('notaryCaseDetailTabs', () => {
    it('should return the three expected tabs', () => {
      expect(notaryCaseDetailTabs(null).map((tab) => tab.id)).toEqual([
        'information',
        'parties',
        'documents',
      ]);
    });

    it('should not create fictional counters', () => {
      expect(notaryCaseDetailTabs(null).map((tab) => tab.count)).toEqual([null, null, null]);
    });

    it('should display the actual counters', () => {
      expect(notaryCaseDetailTabs(CASE).map((tab) => tab.count)).toEqual([null, 3, 5]);
    });

    it('should preserve actual zero counters', () => {
      expect(
        notaryCaseDetailTabs({
          ...CASE,

          partyCount: 0,

          documentCount: 0,
        }).map((tab) => tab.count),
      ).toEqual([null, 0, 0]);
    });
  });

  // ==========================================
  // ÉTAT DU DOSSIER
  // ==========================================

  describe('resolveNotaryCaseDetailState', () => {
    it('should return the matching accepted case', () => {
      expect(
        resolveNotaryCaseDetailState(
          LOADED_STATE,

          CASE.id,

          false,
        ),
      ).toEqual(LOADED_STATE);
    });

    it('should ignore another case', () => {
      expect(
        resolveNotaryCaseDetailState(
          LOADED_STATE,

          'another-case',

          false,
        ),
      ).toEqual({
        status: 'unavailable',
      });
    });

    it('should ignore business data in preview mode', () => {
      expect(
        resolveNotaryCaseDetailState(
          LOADED_STATE,

          CASE.id,

          true,
        ),
      ).toEqual({
        status: 'unavailable',
      });
    });

    it('should require a case identifier', () => {
      expect(
        resolveNotaryCaseDetailState(
          LOADED_STATE,

          null,

          false,
        ),
      ).toEqual({
        status: 'unavailable',
      });
    });

    it('should reject pending associations', () => {
      expect(
        resolveNotaryCaseDetailState(
          {
            status: 'loaded',

            data: {
              ...CASE,

              associationStatus: 'pending',
            },
          },

          CASE.id,

          false,
        ),
      ).toEqual({
        status: 'unavailable',
      });
    });

    it('should preserve matching loading states', () => {
      const state: NotaryCaseDetailState = {
        status: 'loading',

        caseId: CASE.id,
      };

      expect(
        resolveNotaryCaseDetailState(
          state,

          CASE.id,

          false,
        ),
      ).toEqual(state);
    });

    it('should ignore loading states from another case', () => {
      expect(
        resolveNotaryCaseDetailState(
          {
            status: 'loading',

            caseId: 'another-case',
          },

          CASE.id,

          false,
        ),
      ).toEqual({
        status: 'unavailable',
      });
    });

    it('should preserve matching error states', () => {
      const state: NotaryCaseDetailState = {
        status: 'error',

        caseId: CASE.id,

        errorKey: 'test.error',
      };

      expect(
        resolveNotaryCaseDetailState(
          state,

          CASE.id,

          false,
        ),
      ).toEqual(state);
    });

    it('should ignore errors from another case', () => {
      expect(
        resolveNotaryCaseDetailState(
          {
            status: 'error',

            caseId: 'another-case',

            errorKey: 'test.error',
          },

          CASE.id,

          false,
        ),
      ).toEqual({
        status: 'unavailable',
      });
    });
  });
});
