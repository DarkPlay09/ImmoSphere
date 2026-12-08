import type { NotaryClientSummary } from './notary-client.model';

// ==========================================
// CLIENT AFFICHÉ DANS LA LISTE
// ==========================================

export interface NotaryClientListItem extends NotaryClientSummary {
  email: string | null;

  phone: string | null;

  city: string | null;

  associatedAt: string | null;
}

// ==========================================
// STATISTIQUES DES CLIENTS
// ==========================================

export interface NotaryClientCounts {
  associatedClients: number;

  accessibleCases: number;

  pendingRequests: number;
}

// ==========================================
// TRI DES CLIENTS
// ==========================================

export type NotaryClientSort = 'recent' | 'oldest' | 'name-asc' | 'name-desc';

// ==========================================
// DONNÉES DE LA PAGE
// ==========================================

export interface NotaryClients {
  counts: NotaryClientCounts;

  clients: readonly NotaryClientListItem[];
}

// ==========================================
// PAGINATION
// ==========================================

export interface NotaryClientsPage {
  items: readonly NotaryClientListItem[];

  page: number;

  pageSize: number;

  pageCount: number;

  totalItems: number;

  firstItem: number;

  lastItem: number;
}

// ==========================================
// ÉTAT DE LA PAGE
// ==========================================

export type NotaryClientsState =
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

      data: NotaryClients;
    };
