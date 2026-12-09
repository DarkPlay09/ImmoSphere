import type { TemplateRef } from '@angular/core';

// ==========================================
// TRI
// ==========================================

export type DataTableSortDirection = 'asc' | 'desc';

export interface DataTableSort {
  key: string;
  direction: DataTableSortDirection;
}

// ==========================================
// ALIGNEMENT
// ==========================================

export type DataTableAlignment = 'start' | 'center' | 'end';

// ==========================================
// COLONNE
// ==========================================

export interface DataTableColumn<T> {
  id: string;

  labelKey: string;

  width?: string;

  align?: DataTableAlignment;

  sortKey?: string;

  value?: (row: T) => string | number | null | undefined;

  headerTemplate?: TemplateRef<unknown> | null;

  template?: TemplateRef<DataTableCellContext<T>> | null;
}

// ==========================================
// CONTEXTE D'UNE CELLULE PERSONNALISÉE
// ==========================================

export interface DataTableCellContext<T> {
  $implicit: T;

  row: T;

  column: DataTableColumn<T>;
}
