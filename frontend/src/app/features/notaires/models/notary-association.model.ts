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
