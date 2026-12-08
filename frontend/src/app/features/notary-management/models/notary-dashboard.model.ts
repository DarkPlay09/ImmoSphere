import type { NotaryRequestSummary } from './notary-request.model';

import type { NotaryClientSummary } from './notary-client.model';

import type { NotaryDocumentSummary } from './notary-document.model';

import type { NotaryCaseSummary } from './notary-case.model';

// ==========================================
// STATISTIQUES DU TABLEAU DE BORD
// ==========================================

export interface NotaryDashboardCounts {
  pendingRequests: number;

  clients: number;

  availableDocuments: number;
}

// ==========================================
// DONNÉES DU TABLEAU DE BORD
// ==========================================

export interface NotaryDashboard {
  counts: NotaryDashboardCounts;

  pendingRequests: readonly NotaryRequestSummary[];

  recentClients: readonly NotaryClientSummary[];

  recentDocuments: readonly NotaryDocumentSummary[];

  recentCases: readonly NotaryCaseSummary[];

  totalAccessibleCases: number;
}

// ==========================================
// ÉTAT DU TABLEAU DE BORD
// ==========================================

export type NotaryDashboardState =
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

      dashboard: NotaryDashboard;
    };
