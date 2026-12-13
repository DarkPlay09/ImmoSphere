import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';

import { AuthSessionService } from '../../auth/data-access/auth-session.service';

import { PropertyFavoritesApiService } from '../../../shared/properties/data-access/property-favorites-api.service';
import { PropertyFavoritesStore } from '../../../shared/properties/data-access/property-favorites.store';
import { mapPropertySearchResult } from '../../../shared/properties/mappers/property-search.mapper';

import type { PropertySearchApiItem } from '../../../shared/properties/models/property-search-api.model';

export type FavoritesSort = 'default' | 'price-asc' | 'price-desc';

export type MyFavoritesStatus = 'idle' | 'loading' | 'ready' | 'error';

interface FavoritesResult {
  requestKey: string;
  status: 'ready' | 'error';
  items: PropertySearchApiItem[];
}

@Injectable()
export class MyFavoritesStore {
  private readonly api = inject(PropertyFavoritesApiService);
  private readonly favorites = inject(PropertyFavoritesStore);
  private readonly session = inject(AuthSessionService);

  private readonly result = signal<FavoritesResult | null>(null);
  private readonly reloadVersion = signal(0);

  private readonly sortState = signal<FavoritesSort>('default');

  readonly selectedSort = this.sortState.asReadonly();

  private readonly userId = computed(() =>
    this.session.isAuthenticated() ? (this.session.user()?.id ?? null) : null,
  );

  private readonly favoriteIdsKey = computed(() =>
    [...this.favorites.favoriteIds()].sort((a, b) => a - b).join(','),
  );

  private readonly requestKey = computed(() => {
    const userId = this.userId();

    if (userId === null || !this.favorites.isReady()) {
      return null;
    }

    return JSON.stringify([userId, this.favoriteIdsKey(), this.reloadVersion()]);
  });

  private readonly currentResult = computed(() => {
    const key = this.requestKey();
    const result = this.result();

    return key !== null && result?.requestKey === key ? result : null;
  });

  readonly status = computed<MyFavoritesStatus>(() => {
    if (this.userId() === null) {
      return 'idle';
    }

    if (this.favorites.status() === 'error') {
      return 'error';
    }

    if (!this.favorites.isReady()) {
      return 'loading';
    }

    return this.currentResult()?.status ?? 'loading';
  });

  private readonly items = computed(() => {
    const result = this.currentResult();

    if (result?.status !== 'ready') {
      return [];
    }

    const ids = new Set(this.favorites.favoriteIds());

    return result.items.filter((item) => ids.has(item.id));
  });

  readonly properties = computed(() => {
    const items = [...this.items()];
    const sort = this.selectedSort();

    if (sort !== 'default') {
      items.sort((a, b) => {
        if (a.prix === null && b.prix === null) {
          return a.id - b.id;
        }

        if (a.prix === null) {
          return 1;
        }

        if (b.prix === null) {
          return -1;
        }

        const difference = sort === 'price-asc' ? a.prix - b.prix : b.prix - a.prix;

        return difference || a.id - b.id;
      });
    }

    return items.map(mapPropertySearchResult);
  });

  readonly count = computed(() => this.items().length);

  readonly isLoading = computed(() => this.status() === 'loading');

  readonly isEmpty = computed(() => this.status() === 'ready' && this.count() === 0);

  constructor() {
    effect((onCleanup) => {
      const requestKey = this.requestKey();

      if (requestKey === null) {
        this.result.set(null);
        return;
      }

      if (untracked(() => this.favorites.count()) === 0) {
        this.result.set({
          requestKey,
          status: 'ready',
          items: [],
        });

        return;
      }

      const subscription = this.api.getFavoriteProperties().subscribe({
        next: (items) => {
          if (this.requestKey() !== requestKey) {
            return;
          }

          this.result.set({
            requestKey,
            status: 'ready',
            items,
          });
        },

        error: () => {
          if (this.requestKey() !== requestKey) {
            return;
          }

          this.result.set({
            requestKey,
            status: 'error',
            items: [],
          });
        },
      });

      onCleanup(() => subscription.unsubscribe());
    });
  }

  setSort(sort: FavoritesSort): void {
    this.sortState.set(sort);
  }

  retry(): void {
    if (this.favorites.status() === 'error') {
      this.favorites.retryLoad();
      return;
    }

    if (this.status() === 'error') {
      this.reloadVersion.update((version) => version + 1);
    }
  }
}
