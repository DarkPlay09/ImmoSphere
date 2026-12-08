export interface NotaryEligibleFile {
  id: string;
  reference?: string | null;
  title: string;
  location: string | null;
  imageUrl: string | null;
  price: number | null;
  transactionType: 'purchase' | 'sale' | 'rental' | 'other';
  statusLabel: string | null;
  isActive?: boolean;
}

export type NotaryEligibleFilesState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'success'; items: readonly NotaryEligibleFile[] }
  | { status: 'error' };

export interface NotaryAssociationSelection {
  notaryId: string;
  fileId: string;
}

export interface NotaryAssociationRequest extends NotaryAssociationSelection {
  message: string | null;
  previousNotaryId?: string;
}

export type NotaryAssociationSubmissionState =
  'idle' | 'submitting' | 'success' | 'error' | 'uncertain' | 'conflict';

export const NOTARY_ASSOCIATION_MAX_MESSAGE_LENGTH = 1000;

export interface NotaryAssociationReceipt {
  requestId: string;
  notaryId: string;
  fileId: string;
  notaryName: string;
  officeName: string | null;
  fileTitle: string;
  fileLocation: string | null;
  submittedAtUtc: string;
  status: 'pending';
}

export interface NotaryChangeContext {
  file: NotaryEligibleFile;
  currentNotary: {
    id: string;
    fullName: string;
    officeName: string | null;
    imageUrl: string | null;
  };
}

export interface NotaryChangeContextRequest {
  fileId: string;
  userId: string;
  revision: number;
}

export type NotaryChangeContextState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'success'; context: NotaryChangeContext }
  | { status: 'blocked'; reason: 'closed' | 'pending' | 'forbidden' }
  | { status: 'error' };
