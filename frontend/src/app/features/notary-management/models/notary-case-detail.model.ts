import type { NotaryCaseListItem, NotaryCaseListProperty } from './notary-cases.model';

import type { NotaryCaseInformation } from './notary-case-information.model';

// ==========================================
// ONGLETS DU DOSSIER
// ==========================================

export type NotaryCaseDetailTab = 'information' | 'parties' | 'documents';

import type { NotaryCaseParties } from './notary-case-parties.model';

import type { NotaryCaseDocument } from './notary-case-documents.model';

// ==========================================
// BIEN IMMOBILIER DU DOSSIER
// ==========================================

export interface NotaryCaseDetailProperty extends NotaryCaseListProperty {
  id: string;

  address: string | null;

  imageUrl: string | null;

  price: number | null;

  peb: string | null;

  floor: number | null;
}

// ==========================================
// DÉTAIL DU DOSSIER
// ==========================================

export interface NotaryCaseDetail
  extends Omit<NotaryCaseListItem, 'property'> {

  property: NotaryCaseDetailProperty;

  expectedAgreementDate: string | null;

  partyCount: number | null;

  information?: NotaryCaseInformation | null;

  parties?: NotaryCaseParties | null;

  documents?: readonly NotaryCaseDocument[] | null;
}

// ==========================================
// ÉTAT DU DOSSIER
// ==========================================

export type NotaryCaseDetailState =
  | {
      status: 'unavailable';
    }
  | {
      status: 'loading';

      caseId: string;
    }
  | {
      status: 'error';

      caseId: string;

      errorKey: string;
    }
  | {
      status: 'loaded';

      data: NotaryCaseDetail;
    };
