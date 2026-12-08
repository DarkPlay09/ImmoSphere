// ==========================================
// DOCUMENT D'UN DOSSIER NOTARIAL
// ==========================================

export interface NotaryDocumentSummary {
  id: string;

  caseId: string;

  caseReference: string;

  name: string;

  mimeType: string | null;

  sizeInBytes: number | null;
}
