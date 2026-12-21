import { HttpErrorResponse } from '@angular/common/http';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import type {
  AdminListingReportFilter,
  AdminListingStateFilter,
  AdminListingsFilters,
} from '../../models/admin-listings.model';

export const ADMIN_ALL_LISTINGS_PAGE_SIZE = 10;
export const ADMIN_ALL_LISTINGS_DEBOUNCE_MS = 300;

export const ADMIN_LISTING_STATES: readonly AdminListingStateFilter[] = [
  'tous',
  'publiee',
  'brouillon',
  'sous_option',
  'vendu',
  'loue',
  'archive',
  'retiree',
];

export const ADMIN_LISTING_REPORT_FILTERS: readonly AdminListingReportFilter[] = [
  'tous',
  'signalees',
  'non_signalees',
];

export function defaultAdminListingsFilters(): AdminListingsFilters {
  return {
    query: '',
    etat: 'tous',
    agenceId: null,
    signalement: 'tous',
    page: 1,
    pageSize: ADMIN_ALL_LISTINGS_PAGE_SIZE,
  };
}

export function hasActiveListingFilters(filters: AdminListingsFilters): boolean {
  return (
    filters.query.length > 0 ||
    filters.etat !== 'tous' ||
    filters.agenceId !== null ||
    filters.signalement !== 'tous'
  );
}

export function resolveListingThumb(imageUrl: string | null): string | null {
  if (!imageUrl) {
    return null;
  }
  return resolveApiImageUrl(imageUrl);
}

export function isListingNotFoundError(error: unknown): boolean {
  return error instanceof HttpErrorResponse && error.status === 404;
}
