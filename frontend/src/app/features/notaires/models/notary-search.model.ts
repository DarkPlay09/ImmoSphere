export interface NotarySearchCriteria {
  name: string;
  city: string;
  province: string;
  maximumPrice: number | null;
}

export type NotarySort = 'name' | 'rating';

export interface NotarySearchQuery {
  criteria: NotarySearchCriteria;
  sort: NotarySort;
  page: number;
}

export interface NotaryApiSearchCriteria {
  name: string | null;
  city: string | null;
  province: string | null;
}

export const DEFAULT_NOTARY_SEARCH: NotarySearchCriteria = {
  name: '',
  city: '',
  province: '',
  maximumPrice: null,
};

export const NOTARY_PAGE_SIZE = 4;

export const NOTARY_MAX_SEARCH_LENGTH = 100;

export const NOTARY_PROVINCES = [
  { value: 'Brabant wallon', labelKey: 'notaries.provinces.walloonBrabant' },
  { value: 'Flandre-Orientale', labelKey: 'notaries.provinces.eastFlanders' },
  { value: 'Hainaut', labelKey: 'notaries.provinces.hainaut' },
  { value: 'Liège', labelKey: 'notaries.provinces.liege' },
  { value: 'Luxembourg', labelKey: 'notaries.provinces.luxembourg' },
  { value: 'Namur', labelKey: 'notaries.provinces.namur' },
] as const;

export function isPostalCode(value: string): boolean {
  return /^\d{4}$/.test(value.trim());
}

export function normalizeSearchText(value: string): string {
  return value.replace(/\0/g, '').trim().slice(0, NOTARY_MAX_SEARCH_LENGTH);
}
