import { describe, expect, it } from 'vitest';

import type { NotaryCaseDocument } from '../../models/notary-case-documents.model';

import {
  caseDocumentTone,
  caseDocumentCategoryKey,
  selectedCaseDocumentIds,
  updateCaseDocumentSelection,
  buildCaseDocumentCommand,
  NOTARY_CASE_DOCUMENTS_KEYS,
} from './notary-case-documents-view';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const DOCUMENT: NotaryCaseDocument = {
  id: 'document-test-1',

  name: 'Document de test',

  description: null,

  category: 'energy',

  mimeType: 'application/pdf',

  sizeInBytes: 120000,

  addedAt: '2026-10-15T10:00:00Z',
};

const DOCUMENTS: readonly NotaryCaseDocument[] = [
  DOCUMENT,

  {
    ...DOCUMENT,

    id: 'document-test-2',

    category: 'technical',
  },

  {
    ...DOCUMENT,

    id: 'document-test-3',

    category: 'legal',
  },
];

describe('Notary case documents view', () => {
  // ==========================================
  // CATÉGORIES
  // ==========================================

  describe('caseDocumentTone', () => {
    it('should use the warning tone for energy documents', () => {
      expect(caseDocumentTone('energy')).toBe('warning');
    });

    it('should use the primary tone for legal documents', () => {
      expect(caseDocumentTone('legal')).toBe('primary');
    });

    it('should use the neutral tone for technical documents', () => {
      expect(caseDocumentTone('technical')).toBe('neutral');
    });
  });

  describe('caseDocumentCategoryKey', () => {
    it('should return the correct translation key', () => {
      expect(caseDocumentCategoryKey('energy')).toBe(
        `${NOTARY_CASE_DOCUMENTS_KEYS}.categories.energy`,
      );
    });
  });

  // ==========================================
  // SÉLECTION DES DOCUMENTS
  // ==========================================

  describe('selectedCaseDocumentIds', () => {
    it('should return an empty selection', () => {
      expect(
        selectedCaseDocumentIds(
          DOCUMENTS,

          new Set(),
        ),
      ).toEqual([]);
    });

    it('should preserve the table order', () => {
      expect(
        selectedCaseDocumentIds(
          DOCUMENTS,

          new Set(['document-test-3', 'document-test-1']),
        ),
      ).toEqual(['document-test-1', 'document-test-3']);
    });

    it('should exclude unavailable documents', () => {
      expect(
        selectedCaseDocumentIds(
          DOCUMENTS,

          new Set(['document-test-1', 'unknown-document']),
        ),
      ).toEqual(['document-test-1']);
    });
  });

  describe('updateCaseDocumentSelection', () => {
    it('should select a document', () => {
      const selection = updateCaseDocumentSelection(
        DOCUMENTS,

        new Set(),

        'document-test-1',

        true,
      );

      expect(selection.has('document-test-1')).toBe(true);
    });

    it('should deselect a document', () => {
      const selection = updateCaseDocumentSelection(
        DOCUMENTS,

        new Set(['document-test-1']),

        'document-test-1',

        false,
      );

      expect(selection.size).toBe(0);
    });

    it('should ignore unknown documents', () => {
      const selection = updateCaseDocumentSelection(
        DOCUMENTS,

        new Set(),

        'unknown-document',

        true,
      );

      expect(selection.size).toBe(0);
    });

    it('should not mutate the previous selection', () => {
      const previous = new Set(['document-test-1']);

      const next = updateCaseDocumentSelection(
        DOCUMENTS,

        previous,

        'document-test-2',

        true,
      );

      expect(previous.size).toBe(1);

      expect(next.size).toBe(2);
    });
  });

  // ==========================================
  // COMMANDES
  // ==========================================

  describe('buildCaseDocumentCommand', () => {
    it('should create an individual download command', () => {
      expect(
        buildCaseDocumentCommand(
          'case-test-1',

          DOCUMENTS,

          ['document-test-1'],

          'download',

          true,
        ),
      ).toEqual({
        caseId: 'case-test-1',

        action: 'download',

        documentIds: ['document-test-1'],
      });
    });

    it('should create a multiple download command', () => {
      const command = buildCaseDocumentCommand(
        'case-test-1',

        DOCUMENTS,

        ['document-test-1', 'document-test-2'],

        'download',

        true,
      );

      expect(command?.documentIds).toHaveLength(2);
    });

    it('should create an email command', () => {
      const command = buildCaseDocumentCommand(
        'case-test-1',

        DOCUMENTS,

        ['document-test-1'],

        'email',

        true,
      );

      expect(command?.action).toBe('email');
    });

    it('should remove duplicate document identifiers', () => {
      const command = buildCaseDocumentCommand(
        'case-test-1',

        DOCUMENTS,

        ['document-test-1', 'document-test-1'],

        'download',

        true,
      );

      expect(command?.documentIds).toEqual(['document-test-1']);
    });

    it('should reject unavailable actions', () => {
      expect(
        buildCaseDocumentCommand(
          'case-test-1',

          DOCUMENTS,

          ['document-test-1'],

          'download',

          false,
        ),
      ).toBeNull();
    });

    it('should reject missing case identifiers', () => {
      expect(
        buildCaseDocumentCommand(
          null,

          DOCUMENTS,

          ['document-test-1'],

          'download',

          true,
        ),
      ).toBeNull();
    });

    it('should reject an empty selection', () => {
      expect(
        buildCaseDocumentCommand(
          'case-test-1',

          DOCUMENTS,

          [],

          'email',

          true,
        ),
      ).toBeNull();
    });

    it('should reject documents outside the current case', () => {
      expect(
        buildCaseDocumentCommand(
          'case-test-1',

          DOCUMENTS,

          ['document-test-1', 'unknown-document'],

          'download',

          true,
        ),
      ).toBeNull();
    });
  });
});
