import { NgTemplateOutlet } from '@angular/common';

import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import type { DataTableColumn, DataTableSort, DataTableSortDirection } from './data-table.model';

import { EmptyStateComponent } from '../empty-state/empty-state.component';

import { LoadingStateComponent } from '../loading-state/loading-state.component';

@Component({
  selector: 'app-data-table',
  standalone: true,

  imports: [NgTemplateOutlet, TranslatePipe, EmptyStateComponent, LoadingStateComponent],

  templateUrl: './data-table.component.html',
  styleUrl: './data-table.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DataTableComponent<T> {
  // ==========================================
  // DONNÉES
  // ==========================================

  readonly rows = input.required<readonly T[]>();

  readonly columns = input.required<readonly DataTableColumn<T>[]>();

  readonly rowKey = input.required<(row: T) => string | number>();

  // ==========================================
  // TRI
  // ==========================================

  readonly sort = input<DataTableSort | null>(null);

  readonly sortChange = output<DataTableSort>();

  // ==========================================
  // ÉTATS
  // ==========================================

  readonly loading = input(false);

  readonly labelKey = input('ui.dataTable.label');

  readonly loadingLabelKey = input('ui.dataTable.loading');

  readonly emptyTitleKey = input('ui.dataTable.emptyTitle');

  readonly emptyDescriptionKey = input<string | null>('ui.dataTable.emptyDescription');

  // ==========================================
  // APPARENCE
  // ==========================================

  readonly compact = input(false);

  readonly striped = input(false);

  // ==========================================
  // AFFICHAGE DES CELLULES
  // ==========================================

  getCellValue(row: T, column: DataTableColumn<T>): string | number {
    return column.value?.(row) ?? '—';
  }

  // ==========================================
  // DIRECTION DU TRI
  // ==========================================

  getSortDirection(column: DataTableColumn<T>): DataTableSortDirection | null {
    const current = this.sort();

    if (!column.sortKey || current?.key !== column.sortKey) {
      return null;
    }

    return current.direction;
  }

  // ==========================================
  // ACCESSIBILITÉ DU TRI
  // ==========================================

  getAriaSort(column: DataTableColumn<T>): 'ascending' | 'descending' | null {
    const direction = this.getSortDirection(column);

    if (direction === 'asc') {
      return 'ascending';
    }

    if (direction === 'desc') {
      return 'descending';
    }

    return null;
  }

  // ==========================================
  // DEMANDE DE TRI
  // ==========================================

  requestSort(column: DataTableColumn<T>): void {
    if (!column.sortKey) {
      return;
    }

    const current = this.getSortDirection(column);

    const direction: DataTableSortDirection = current === 'asc' ? 'desc' : 'asc';

    this.sortChange.emit({
      key: column.sortKey,
      direction,
    });
  }
}
