import type { NotaryClientIdentity } from './notary-client.model';

import type { NotaryPropertySummary } from './notary-property.model';

// ==========================================
// STATUT DE L'ASSOCIATION
// ==========================================

export type NotaryAssociationStatus = 'pending' | 'accepted' | 'refused' | 'expired' | 'replaced';

// ==========================================
// TYPE DE TRANSACTION
// ==========================================

export type NotaryTransactionType = 'purchase' | 'sale' | 'rental';

// ==========================================
// DEMANDE D'ASSOCIATION
// ==========================================

export interface NotaryRequestSummary {
  id: string;

  status: NotaryAssociationStatus;

  transactionType: NotaryTransactionType;

  receivedAt: string;

  client: NotaryClientIdentity;

  property: NotaryPropertySummary;
}
