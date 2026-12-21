import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';

import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';

import { PropertyCardComponent } from '../../../../shared/properties/components/property-card/property-card.component';
import { PropertySearchCardComponent } from '../../../../shared/properties/components/property-search-card/property-search-card';

import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';

import type { PaginationState } from '../../../../shared/ui/pagination/pagination.model';

import { MyFavoritesStore, type FavoritesSort } from '../../data-access/my-favorites.store';

type FavoritesView = 'grid' | 'list';

@Component({
  selector: 'app-my-favorites',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    ManagementPageHeaderComponent,
    PropertyCardComponent,
    PropertySearchCardComponent,
    ActionButtonComponent,
    AlertComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    PaginationComponent,
  ],
  providers: [MyFavoritesStore],
  templateUrl: './my-favorites.component.html',
  styleUrl: './my-favorites.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyFavoritesComponent {
  private readonly router = inject(Router);

  readonly store = inject(MyFavoritesStore);

  readonly view = signal<FavoritesView>('grid');

  readonly pageSize = 6;

  private readonly requestedPage = signal(1);

  readonly pageCount = computed(() => Math.max(1, Math.ceil(this.store.count() / this.pageSize)));

  readonly page = computed(() => Math.min(this.requestedPage(), this.pageCount()));

  readonly visibleProperties = computed(() => {
    const start = (this.page() - 1) * this.pageSize;

    return this.store.properties().slice(start, start + this.pageSize);
  });

  readonly sortOptions: readonly {
    value: FavoritesSort;
    labelKey: string;
  }[] = [
    {
      value: 'default',
      labelKey: 'myFavorites.sort.default',
    },
    {
      value: 'price-asc',
      labelKey: 'myFavorites.sort.priceAsc',
    },
    {
      value: 'price-desc',
      labelKey: 'myFavorites.sort.priceDesc',
    },
  ];

  setView(view: FavoritesView): void {
    this.view.set(view);
  }

  changeSort(value: string): void {
    const option = this.sortOptions.find((item) => item.value === value);

    if (!option) {
      return;
    }

    this.store.setSort(option.value);
    this.requestedPage.set(1);
  }

  changePage(state: PaginationState): void {
    if (!Number.isSafeInteger(state.page) || state.page < 1 || state.page > this.pageCount()) {
      return;
    }

    this.requestedPage.set(state.page);
  }

  openProperty(propertyId: number): void {
    void this.router.navigate(['/properties', propertyId]);
  }
}
