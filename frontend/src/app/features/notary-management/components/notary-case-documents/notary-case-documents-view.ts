import type { UiTone } from '../../../../shared/ui/ui-tone.model';

import type {
  NotaryCaseDocument,
  NotaryCaseDocumentCategory,
  NotaryCaseDocumentAction,
  NotaryCaseDocumentCommand,
} from '../../models/notary-case-documents.model';

// ==========================================
// CONFIGURATION
// ==========================================

export const NOTARY_CASE_DOCUMENTS_KEYS = 'notaryManagement.cases.detail.documents';

export const NOTARY_CASE_DOCUMENTS_ICONS = 'icons/notary-case-documents';

// ==========================================
// CATÉGORIES ET COULEURS
// ==========================================

const DOCUMENT_TONES: Readonly<Record<NotaryCaseDocumentCategory, UiTone>> = {
  energy: 'warning',

  technical: 'neutral',

  plan: 'primary',

  administrative: 'neutral',

  legal: 'primary',

  other: 'neutral',
};

export function caseDocumentTone(category: NotaryCaseDocumentCategory): UiTone {
  return DOCUMENT_TONES[category] ?? 'neutral';
}

export function caseDocumentCategoryKey(category: NotaryCaseDocumentCategory): string {
  const validCategory = Object.prototype.hasOwnProperty.call(DOCUMENT_TONES, category)
    ? category
    : 'other';

  return `${NOTARY_CASE_DOCUMENTS_KEYS}.categories.${validCategory}`;
}

// ==========================================
// IDENTIFIANTS SÉLECTIONNÉS
// ==========================================

export function selectedCaseDocumentIds(
  documents: readonly NotaryCaseDocument[],

  selection: ReadonlySet<string>,
): string[] {
  return [
    ...new Set(
      documents.filter((document) => selection.has(document.id)).map((document) => document.id),
    ),
  ];
}

// ==========================================
// MODIFICATION DE LA SÉLECTION
// ==========================================

export function updateCaseDocumentSelection(
  documents: readonly NotaryCaseDocument[],

  selection: ReadonlySet<string>,

  documentId: string,

  checked: boolean,
): ReadonlySet<string> {
  const next = new Set(
    selectedCaseDocumentIds(
      documents,

      selection,
    ),
  );

  if (!documents.some((document) => document.id === documentId)) {
    return next;
  }

  if (checked) {
    next.add(documentId);
  } else {
    next.delete(documentId);
  }

  return next;
}

// ==========================================
// PRÉPARATION D'UNE COMMANDE
// ==========================================

export function buildCaseDocumentCommand(
  caseId: string | null,

  documents: readonly NotaryCaseDocument[],

  requestedIds: readonly string[],

  action: NotaryCaseDocumentAction,

  available: boolean,
): NotaryCaseDocumentCommand | null {
  if (!available || !caseId?.trim() || requestedIds.length === 0) {
    return null;
  }

  const allowedIds = new Set(documents.map((document) => document.id));

  const documentIds = [...new Set(requestedIds)];

  if (documentIds.some((id) => !id.trim() || !allowedIds.has(id))) {
    return null;
  }

  return {
    caseId,

    action,

    documentIds,
  };
}
