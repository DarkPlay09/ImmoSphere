import type { NotaryClientCaseDocument } from './notary-client-detail.model';

// ==========================================
// CATÉGORIES DE DOCUMENTS
// ==========================================

export type NotaryCaseDocumentCategory =
  'energy' | 'technical' | 'plan' | 'administrative' | 'legal' | 'other';

// ==========================================
// DOCUMENT DU DOSSIER NOTARIAL
// ==========================================

export interface NotaryCaseDocument extends Omit<NotaryClientCaseDocument, 'category'> {
  category: NotaryCaseDocumentCategory;

  addedAt: string | null;
}

// ==========================================
// ACTIONS DISPONIBLES
// ==========================================

export type NotaryCaseDocumentAction = 'download' | 'email';

// ==========================================
// COMMANDE TRANSMISE AU FUTUR SERVICE
// ==========================================

export interface NotaryCaseDocumentCommand {
  caseId: string;

  action: NotaryCaseDocumentAction;

  documentIds: readonly string[];
}
