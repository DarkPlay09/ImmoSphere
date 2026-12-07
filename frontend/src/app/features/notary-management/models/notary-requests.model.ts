import type { NotaryRequestSummary } from './notary-request.model';

import type { NotaryPropertySummary } from './notary-property.model';

// ==========================================
// FILTRES DES DEMANDES
// ==========================================

export type NotaryRequestFilter = 'all' | 'pending' | 'accepted' | 'refused';

// ==========================================
// STATISTIQUES DES DEMANDES
// ==========================================

export interface NotaryRequestCounts {
  pending: number;

  accepted: number;

  refused: number;
}

// ==========================================
// BIEN ASSOCIÉ À UNE DEMANDE
// ==========================================

export interface NotaryRequestProperty extends NotaryPropertySummary {
  reference: string | null;

  peb: string | null;
}

// ==========================================
// DEMANDE AFFICHÉE DANS LA LISTE
// ==========================================

export interface NotaryRequestListItem extends NotaryRequestSummary {
  reference: string;

  property: NotaryRequestProperty;
}

// ==========================================
// DONNÉES DE LA PAGE
// ==========================================

export interface NotaryRequests {
  counts: NotaryRequestCounts;

  requests: readonly NotaryRequestListItem[];
}

// ==========================================
// ÉTAT DE LA PAGE
// ==========================================

export type NotaryRequestsState =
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

      data: NotaryRequests;
    };
