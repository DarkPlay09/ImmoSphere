import type { NotaryCaseSummary } from './notary-case.model';

import type { NotaryClientListItem } from './notary-clients.model';

// ==========================================
// TYPES DE TRANSACTION
// ==========================================

export type NotaryCaseTransaction = 'purchase' | 'rental' | 'other';

// ==========================================
// IDENTITÉ DU CLIENT
// ==========================================

export type NotaryCaseListClient = Pick<
  NotaryClientListItem,
  'id' | 'firstName' | 'lastName' | 'avatarUrl'
>;

// ==========================================
// BIEN IMMOBILIER
// ==========================================

export interface NotaryCaseListProperty {
  title: string;

  city: string | null;

  postalCode: string | null;

  locationLabel: string | null;
}

// ==========================================
// DOSSIER AFFICHÉ DANS LA LISTE
// ==========================================

export interface NotaryCaseListItem extends Pick<
  NotaryCaseSummary,
  'id' | 'reference' | 'associationStatus'
> {
  client: NotaryCaseListClient;

  property: NotaryCaseListProperty;

  transactionType: NotaryCaseTransaction;

  documentCount: number | null;

  validatedAt: string | null;
}

// ==========================================
// STATISTIQUES
// ==========================================

export interface NotaryCaseCounts {
  accessibleCases: number;

  associatedClients: number;

  availableDocuments: number;
}

// ==========================================
// FILTRES
// ==========================================

export type NotaryCaseTransactionFilter = 'all' | NotaryCaseTransaction;

export type NotaryCaseDocumentFilter = 'all' | 'available' | 'empty';

export type NotaryCaseSort = 'recent' | 'oldest' | 'reference-asc' | 'reference-desc';

export interface NotaryCaseFilters {
  search: string;

  transaction: NotaryCaseTransactionFilter;

  documents: NotaryCaseDocumentFilter;
}

// ==========================================
// DONNÉES DE LA PAGE
// ==========================================

export interface NotaryCases {
  counts: NotaryCaseCounts;

  cases: readonly NotaryCaseListItem[];
}

// ==========================================
// ÉTAT DE LA PAGE
// ==========================================

export type NotaryCasesState =
  | {
      status: 'unavailable';
    }
  | {
      status: 'loading';
    }
  | {
      status: 'error';

      errorKey: string;
    }
  | {
      status: 'loaded';

      data: NotaryCases;
    };
