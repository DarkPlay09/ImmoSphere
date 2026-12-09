import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import { SelectComponent, type SelectOption } from '../select/select.component';

import type { PaginationItem, PaginationState } from './pagination.model';

@Component({
  selector: 'app-pagination',
  standalone: true,

  imports: [TranslatePipe, SelectComponent],

  templateUrl: './pagination.component.html',
  styleUrl: './pagination.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaginationComponent {
  // ==========================================
  // CONFIGURATION
  // ==========================================

  readonly page = input(1);

  readonly pageSize = input(10);

  readonly totalItems = input.required<number>();

  readonly pageSizeOptions = input<readonly number[]>([10, 25, 50, 100]);

  // ==========================================
  // APPARENCE
  // ==========================================

  readonly showSummary = input(true);

  readonly showPageSize = input(true);

  readonly showFirstLast = input(true);

  readonly hideSinglePage = input(true);

  readonly disabled = input(false);

  readonly loading = input(false);

  readonly previousIconSrc = input<string | null>(null);

  readonly nextIconSrc = input<string | null>(null);

  // ==========================================
  // ÉVÉNEMENT
  // ==========================================

  readonly paginationChange = output<PaginationState>();

  // ==========================================
  // VALIDATION DES VALEURS
  // ==========================================

  readonly safeTotalItems = computed(() => {
    const total = this.totalItems();

    return Number.isSafeInteger(total) && total >= 0 ? total : 0;
  });

  readonly safePageSize = computed(() => {
    const size = this.pageSize();

    return Number.isSafeInteger(size) && size > 0 ? size : 10;
  });

  // ==========================================
  // NOMBRE TOTAL DE PAGES
  // ==========================================

  readonly totalPages = computed(() => Math.ceil(this.safeTotalItems() / this.safePageSize()));

  // ==========================================
  // PAGE ACTUELLE
  // ==========================================

  readonly currentPage = computed(() => {
    const page = this.page();

    const validPage = Number.isSafeInteger(page) ? page : 1;

    return Math.min(Math.max(1, validPage), Math.max(1, this.totalPages()));
  });

  // ==========================================
  // INTERVALLE DES RÉSULTATS
  // ==========================================

  readonly firstItem = computed(() => {
    if (this.safeTotalItems() === 0) {
      return 0;
    }

    return (this.currentPage() - 1) * this.safePageSize() + 1;
  });

  readonly lastItem = computed(() =>
    Math.min(this.currentPage() * this.safePageSize(), this.safeTotalItems()),
  );

  // ==========================================
  // ÉTATS DE NAVIGATION
  // ==========================================

  readonly isDisabled = computed(() => this.disabled() || this.loading());

  readonly canGoPrevious = computed(() => !this.isDisabled() && this.currentPage() > 1);

  readonly canGoNext = computed(() => !this.isDisabled() && this.currentPage() < this.totalPages());

  readonly showNavigation = computed(
    () => this.totalPages() > 0 && (!this.hideSinglePage() || this.totalPages() > 1),
  );

  // ==========================================
  // OPTIONS DU SELECT
  // ==========================================

  readonly sizeOptions = computed<readonly SelectOption<number>[]>(() => {
    const sizes = [...this.pageSizeOptions(), this.safePageSize()];

    return [...new Set(sizes)]
      .filter((size) => Number.isSafeInteger(size) && size > 0)
      .sort((a, b) => a - b)
      .map((size) => ({
        value: size,
        label: String(size),
      }));
  });

  // ==========================================
  // GÉNÉRATION DES NUMÉROS DE PAGES
  // ==========================================

  readonly items = computed<readonly PaginationItem[]>(() => {
    const total = this.totalPages();
    const current = this.currentPage();

    if (total === 0) {
      return [];
    }

    const pages = new Set<number>();

    if (total <= 7) {
      for (let page = 1; page <= total; page++) {
        pages.add(page);
      }
    } else {
      pages.add(1);
      pages.add(total);

      if (current <= 3) {
        for (let page = 2; page <= 5; page++) {
          pages.add(page);
        }
      } else if (current >= total - 2) {
        for (let page = total - 4; page < total; page++) {
          pages.add(page);
        }
      } else {
        pages.add(current - 1);
        pages.add(current);
        pages.add(current + 1);
      }
    }

    const sortedPages = [...pages]
      .filter((page) => page >= 1 && page <= total)
      .sort((a, b) => a - b);

    const items: PaginationItem[] = [];

    let previous = 0;

    for (const page of sortedPages) {
      if (previous > 0 && page - previous === 2) {
        items.push({
          id: `page-${previous + 1}`,
          type: 'page',
          page: previous + 1,
        });
      } else if (previous > 0 && page - previous > 2) {
        items.push({
          id: `ellipsis-${previous}-${page}`,
          type: 'ellipsis',
        });
      }

      items.push({
        id: `page-${page}`,
        type: 'page',
        page,
      });

      previous = page;
    }

    return items;
  });

  // ==========================================
  // CHANGEMENT DE PAGE
  // ==========================================

  goToPage(page: number): void {
    if (
      this.isDisabled() ||
      !Number.isSafeInteger(page) ||
      page < 1 ||
      page > this.totalPages() ||
      page === this.currentPage()
    ) {
      return;
    }

    this.paginationChange.emit({
      page,
      pageSize: this.safePageSize(),
    });
  }

  goToFirst(): void {
    this.goToPage(1);
  }

  goToPrevious(): void {
    this.goToPage(this.currentPage() - 1);
  }

  goToNext(): void {
    this.goToPage(this.currentPage() + 1);
  }

  goToLast(): void {
    this.goToPage(this.totalPages());
  }

  // ==========================================
  // CHANGEMENT DE TAILLE
  // ==========================================

  changePageSize(size: number): void {
    if (
      this.isDisabled() ||
      size === this.safePageSize() ||
      !this.sizeOptions().some((option) => option.value === size)
    ) {
      return;
    }

    this.paginationChange.emit({
      page: 1,
      pageSize: size,
    });
  }
}
