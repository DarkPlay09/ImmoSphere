import { EMPTY, Observable, expand, map, reduce, throwError } from 'rxjs';

import type {
  PropertySearchApiItem,
  PropertySearchApiResponse,
  PropertySearchQuery,
} from '../models/property-search-api.model';

import type { PropertySearchOption } from '../models/property-search-options.model';

// ==========================================
// CONFIGURATION
// ==========================================

const API_PAGE_SIZE = 50;

const DEFAULT_PAGE_SIZE = 12;

type SearchRequest = (query: PropertySearchQuery) => Observable<PropertySearchApiResponse>;

interface ProvinceSearchAccumulator {
  total: number;

  properties: PropertySearchApiItem[];
}

// ==========================================
// NORMALISATION DES IDENTIFIANTS
// ==========================================

export function readProvinceIds(values: readonly string[]): number[] {
  return [
    ...new Set(
      values
        .filter((value) => /^\d+$/.test(value))
        .map(Number)
        .filter((id) => Number.isSafeInteger(id) && id > 0 && id <= 2147483647),
    ),
  ];
}

// ==========================================
// NORMALISATION DES LIBELLÉS
// ==========================================

function normalizeProvince(value: string | null | undefined): string {
  return (value ?? '').normalize('NFC').trim().toLowerCase();
}

// ==========================================
// RECHERCHE MULTIPROVINCE
// ==========================================

export function searchByProvinces(
  query: PropertySearchQuery,

  provinceIds: readonly number[],

  options: readonly PropertySearchOption[],

  search: SearchRequest,
): Observable<PropertySearchApiResponse> {
  const ids = [...new Set(provinceIds)];

  const selectedProvinces = options.filter((province) => ids.includes(province.id));

  if (selectedProvinces.length !== ids.length) {
    return throwError(() => new Error('Province de recherche inconnue.'));
  }

  const baseQuery = { ...query };

  delete baseQuery.provinceId;

  // ==========================================
  // RECHERCHE CLASSIQUE
  // ==========================================

  if (ids.length === 0) {
    return search(baseQuery);
  }

  if (ids.length === 1) {
    return search({
      ...baseQuery,

      provinceId: ids[0],
    });
  }

  // ==========================================
  // CRITÈRES DE PAGINATION
  // ==========================================

  const page = Math.max(1, query.page ?? 1);

  const pageSize = Math.min(
    API_PAGE_SIZE,

    Math.max(
      1,

      query.taillePage ?? DEFAULT_PAGE_SIZE,
    ),
  );

  const start = (page - 1) * pageSize;

  const end = start + pageSize;

  const provinceNames = new Set(
    selectedProvinces.map((province) => normalizeProvince(province.libelle)),
  );

  // ==========================================
  // LECTURE DES PAGES DU BACKEND
  // ==========================================

  const requestPage = (pageNumber: number) =>
    search({
      ...baseQuery,

      page: pageNumber,

      taillePage: API_PAGE_SIZE,
    });

  return requestPage(1).pipe(
    expand(
      (response) => (response.page < response.nombrePages ? requestPage(response.page + 1) : EMPTY),

      1,
    ),

    // ========================================
    // FILTRAGE ET PAGINATION GLOBALE
    // ========================================

    reduce(
      (
        accumulator: ProvinceSearchAccumulator,

        response: PropertySearchApiResponse,
      ) => {
        for (const property of response.biens) {
          const province = normalizeProvince(property.province);

          if (!provinceNames.has(province)) {
            continue;
          }

          if (accumulator.total >= start && accumulator.total < end) {
            accumulator.properties.push(property);
          }

          accumulator.total++;
        }

        return accumulator;
      },

      {
        total: 0,

        properties: [],
      } as ProvinceSearchAccumulator,
    ),

    // ========================================
    // RECONSTRUCTION DE LA RÉPONSE
    // ========================================

    map((result) => ({
      biens: result.properties,

      total: result.total,

      page,

      taillePage: pageSize,

      nombrePages: Math.ceil(result.total / pageSize),
    })),
  );
}
