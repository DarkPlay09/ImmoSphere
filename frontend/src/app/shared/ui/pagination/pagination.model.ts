// ==========================================
// ÉTAT DE LA PAGINATION
// ==========================================

export interface PaginationState {
  page: number;

  pageSize: number;
}

// ==========================================
// ÉLÉMENTS DE NAVIGATION
// ==========================================

export type PaginationItem =
  | {
      id: string;
      type: 'page';
      page: number;
    }
  | {
      id: string;
      type: 'ellipsis';
    };
