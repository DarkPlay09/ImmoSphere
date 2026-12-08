import type { NotaryClientIdentity } from './notary-client.model';

import type { NotaryRequestListItem, NotaryRequestProperty } from './notary-requests.model';

// ==========================================
// INFORMATIONS DU DEMANDEUR
// ==========================================

export interface NotaryRequestClientDetail extends NotaryClientIdentity {
  email: string | null;

  phone: string | null;

  roleLabel: string | null;
}

// ==========================================
// AGENCE IMMOBILIÈRE
// ==========================================

export interface NotaryRequestAgency {
  id: string;

  name: string;

  logoUrl: string | null;

  agentName: string | null;

  contacted: boolean | null;
}

// ==========================================
// INFORMATIONS DU BIEN IMMOBILIER
// ==========================================

export interface NotaryRequestPropertyDetail extends NotaryRequestProperty {
  bedrooms: number | null;

  livingArea: number | null;

  energyConsumption: number | null;

  agency: NotaryRequestAgency | null;
}

// ==========================================
// MESSAGE DU DEMANDEUR
// ==========================================

export interface NotaryRequestMessage {
  content: string;

  sentAt: string | null;
}

// ==========================================
// DEMANDE D'ASSOCIATION DÉTAILLÉE
// ==========================================

export interface NotaryRequestDetail extends NotaryRequestListItem {
  client: NotaryRequestClientDetail;

  property: NotaryRequestPropertyDetail;

  deedTypeLabel: string | null;

  message: NotaryRequestMessage | null;
}

// ==========================================
// ÉTAT DE CHARGEMENT DU DÉTAIL
// ==========================================

export type NotaryRequestDetailState =
  | {
      status: 'unavailable';
    }
  | {
      status: 'loading';

      requestId: string;
    }
  | {
      status: 'error';

      requestId: string;

      errorKey: string;
    }
  | {
      status: 'loaded';

      detail: NotaryRequestDetail;
    };
