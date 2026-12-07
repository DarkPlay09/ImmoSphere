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
}

export type NotaryAssociationSubmissionState =
  'idle' | 'submitting' | 'success' | 'error' | 'uncertain';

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
