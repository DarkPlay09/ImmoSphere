import type { NotaryDirectoryEntry } from './notary-directory.model';

import type { Avis, AvisSummary } from '../../../shared/avis/models/avis.model';

export interface NotaryDetail extends NotaryDirectoryEntry {
  summary?: string | null;
  phone?: string | null;
  openingHours?: string | null;
  openingHoursNote?: string | null;
  judicialDistrict?: string | null;
  latitude?: number | null;
  longitude?: number | null;
  parkingInformation?: string | null;
  transportInformation?: string | null;
  accessibilityInformation?: string | null;
  reviewSummary?: AvisSummary | null;
  reviews?: readonly Avis[];
}

export type NotaryDetailState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'success'; notary: NotaryDetail }
  | { status: 'not-found' }
  | { status: 'error' };
