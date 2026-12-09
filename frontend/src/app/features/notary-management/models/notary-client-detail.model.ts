import type { NotaryClientListItem } from './notary-clients.model';

import type { NotaryCaseSummary } from './notary-case.model';

import type { NotaryPropertySummary } from './notary-property.model';

import type { NotaryRequestListItem } from './notary-requests.model';

// ==========================================
// AGENCE IMMOBILIÈRE
// ==========================================

export interface NotaryClientCaseAgency {
  id: string;

  name: string;

  logoUrl: string | null;

  agentName: string | null;

  ipiNumber: string | null;

  phone: string | null;
}

// ==========================================
// BIEN IMMOBILIER
// ==========================================

export interface NotaryClientCaseProperty extends NotaryPropertySummary {
  address: string | null;

  peb: string | null;

  livingArea: number | null;

  bedrooms: number | null;

  terraceArea: number | null;

  cadastralIncome: number | null;

  floor: number | null;

  totalFloors: number | null;

  agency: NotaryClientCaseAgency | null;
}

// ==========================================
// DOCUMENTS JUSTIFICATIFS
// ==========================================

export type NotaryClientDocumentCategory =
  'cadastral' | 'energy' | 'electricity' | 'agreement' | 'planning' | 'other';

export interface NotaryClientCaseDocument {
  id: string;

  name: string;

  description: string | null;

  category: NotaryClientDocumentCategory;

  mimeType: string | null;

  sizeInBytes: number | null;
}

// ==========================================
// DOSSIERS ASSOCIÉS
// ==========================================

export interface NotaryClientAssociatedCase extends NotaryCaseSummary {
  property: NotaryClientCaseProperty;

  transactionType: NotaryRequestListItem['transactionType'];

  receivedAt: string | null;

  validatedAt: string | null;

  documents: readonly NotaryClientCaseDocument[] | null;

  archiveSizeInBytes: number | null;
}

// ==========================================
// FICHE CLIENT
// ==========================================

export interface NotaryClientDetail extends NotaryClientListItem {
  officialAddress: string | null;

  roleLabel: string | null;

  description: string | null;

  currentCaseId: string | null;

  cases: readonly NotaryClientAssociatedCase[];
}

// ==========================================
// ÉTAT DE LA FICHE CLIENT
// ==========================================

export type NotaryClientDetailState =
  | {
      status: 'unavailable';
    }
  | {
      status: 'loading';

      clientId: string;
    }
  | {
      status: 'error';

      clientId: string;

      errorKey: string;
    }
  | {
      status: 'loaded';

      data: NotaryClientDetail;
    };

// ==========================================
// COMMANDES DE TÉLÉCHARGEMENT
// ==========================================

export type NotaryClientDownloadCommand =
  | {
      caseId: string;

      type: 'document';

      documentId: string;
    }
  | {
      caseId: string;

      type: 'archive';
    };
