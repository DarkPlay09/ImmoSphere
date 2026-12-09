import { EMPTY, expand, map, reduce, throwError } from 'rxjs';
import type { Observable } from 'rxjs';

import type {
  PropertySearchApiItem,
  PropertySearchApiResponse,
  PropertySearchQuery,
} from '../models/property-search-api.model';
import type { PropertySearchOption } from '../models/property-search-options.model';

// ==========================================
// CONFIGURATION ET CONTRATS
// ==========================================

const API_PAGE_SIZE = 50;
const DEFAULT_PAGE_SIZE = 12;

type SearchRequest = (query: PropertySearchQuery) => Observable<PropertySearchApiResponse>;

interface ProvinceSearchAccumulator {
  total: number;
  properties: PropertySearchApiItem[];
}

// ==========================================
// NORMALISATION DES PROVINCES
// ==========================================

export function readProvinceIds(values: readonly string[]): number[] {
  return [...new Set(values.map(Number).filter((id) => Number.isSafeInteger(id) && id > 0))];
}

function normalizeProvince(value: string | null | undefined): string {
  return (value ?? '').normalize('NFD').replace(/[\u0300-\u036f]/g, '')
    .toLowerCase().trim().replace(/[-\s]+/g, ' ');
}

// ==========================================
// RECHERCHE COMBINÉE ET PAGINATION
// ==========================================

export function searchByProvinces(
  query: PropertySearchQuery,
  provinceIds: readonly number[],
  options: readonly PropertySearchOption[],
  search: SearchRequest,
  additionalFilter?: (property: PropertySearchApiItem) => boolean,
): Observable<PropertySearchApiResponse> {
  const ids = [...new Set(provinceIds)];
  const selectedProvinces = options.filter((province) => ids.includes(province.id));

  if (selectedProvinces.length !== ids.length) {
    return throwError(() => new Error('Province de recherche inconnue.'));
  }

  const baseQuery = { ...query };
  delete baseQuery.provinceId;

  if (ids.length === 1) {
    baseQuery.provinceId = ids[0];
  }

  if (ids.length <= 1 && !additionalFilter) {
    return search(baseQuery);
  }

  const page = Math.max(1, query.page ?? 1);
  const pageSize = Math.min(API_PAGE_SIZE, Math.max(1, query.taillePage ?? DEFAULT_PAGE_SIZE));
  const start = (page - 1) * pageSize;
  const end = start + pageSize;

  const provinceNames = new Set(selectedProvinces.map((province) => normalizeProvince(province.libelle)));

  const requestPage = (pageNumber: number) => search({
    ...baseQuery,
    page: pageNumber,
    taillePage: API_PAGE_SIZE,
  });

  // Parcours séquentiel des pages, dans l'ordre de tri du serveur.
  return requestPage(1).pipe(
    expand((response) => response.page < response.nombrePages
      ? requestPage(response.page + 1)
      : EMPTY, 1),
    reduce((accumulator: ProvinceSearchAccumulator, response: PropertySearchApiResponse) => {
      for (const property of response.biens) {
        if (ids.length > 1 && !provinceNames.has(normalizeProvince(property.province))) {
          continue;
        }

        if (additionalFilter && !additionalFilter(property)) {
          continue;
        }

        if (accumulator.total >= start && accumulator.total < end) {
          accumulator.properties.push(property);
        }

        accumulator.total++;
      }

      return accumulator;
    }, { total: 0, properties: [] } as ProvinceSearchAccumulator),
    map((result) => ({
      biens: result.properties,
      total: result.total,
      page,
      taillePage: pageSize,
      nombrePages: Math.ceil(result.total / pageSize),
    })),
  );
}
