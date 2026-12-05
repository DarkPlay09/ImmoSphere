export interface NotarySearchCriteria {
  name: string;
  city: string;
  province: string;
  maximumPrice: number | null;
}

export type NotarySort = 'name' | 'relevance' | 'rating';

export const DEFAULT_NOTARY_SEARCH: NotarySearchCriteria = {
  name: '',
  city: '',
  province: '',
  maximumPrice: null,
};
