import type { NotaryClientIdentity } from './notary-client.model';

import type { NotaryPropertySummary } from './notary-property.model';

import type { NotaryAssociationStatus } from './notary-request.model';

// ==========================================
// RÉSUMÉ D'UN DOSSIER IMMOBILIER
// ==========================================

export interface NotaryCaseSummary {
  id: string;

  reference: string;

  client: NotaryClientIdentity;

  property: NotaryPropertySummary;

  associationStatus: NotaryAssociationStatus;

  documentCount: number;
}
