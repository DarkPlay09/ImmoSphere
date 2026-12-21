export interface NotaryDirectoryEntry {
  id: string;
  fullName: string;
  province: string;
  languages: readonly string[];
  email: string;
  street: string | null;
  number: string | null;
  box: string | null;
  postalCode: string | null;
  city: string | null;
  description: string | null;
  officeName?: string | null;
  imageUrl?: string | null;
  phone?: string | null;
  bceNumber?: string | null;
  isVerified?: boolean;
  isIdentityVerified?: boolean;
  isBceValidated?: boolean;
  expertiseKeys?: readonly string[];
  rating?: number | null;
  reviewCount?: number | null;
  indicativePrice?: number | null;
}

export type NotaryDirectoryStatus = 'idle' | 'loading' | 'success' | 'error';

export interface NotaryDirectoryState {
  status: NotaryDirectoryStatus;
  items: readonly NotaryDirectoryEntry[];
}

export const INITIAL_NOTARY_DIRECTORY_STATE: NotaryDirectoryState = {
  status: 'idle',
  items: [],
};
