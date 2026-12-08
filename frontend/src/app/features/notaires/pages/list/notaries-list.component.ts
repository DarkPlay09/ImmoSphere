import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

import { NotaryDirectoryCardComponent } from '../../components/notary-directory-card/notary-directory-card.component';
import { NotariesSearchFormComponent } from '../../components/notaries-search-form/notaries-search-form.component';

import { NotaryChangeContextService } from '../../data-access/notary-change-context.service';
import { NotaryChangeBannerComponent } from '../../components/notary-change-banner/notary-change-banner.component';

import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import type { PaginationState } from '../../../../shared/ui/pagination/pagination.model';

import { INITIAL_NOTARY_DIRECTORY_STATE } from '../../models/notary-directory.model';

import type { NotaryDirectoryState } from '../../models/notary-directory.model';

import { NotariesApiService } from '../../data-access/notaries-api.service';

import {
  DEFAULT_NOTARY_SEARCH,
  NOTARY_PAGE_SIZE,
  isPostalCode,
  normalizeSearchText,
} from '../../models/notary-search.model';

import type {
  NotaryApiSearchCriteria,
  NotarySearchCriteria,
  NotarySearchQuery,
  NotarySort,
} from '../../models/notary-search.model';

@Component({
  selector: 'app-notaries-list',
  standalone: true,
  imports: [
    TranslatePipe,
    RouterLink,
    NotaryDirectoryCardComponent,
    NotariesSearchFormComponent,
    PaginationComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    AlertComponent,
    NotaryChangeBannerComponent,
  ],
  providers: [NotaryChangeContextService],
  templateUrl: './notaries-list.component.html',
  styleUrl: './notaries-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotariesListComponent {
  private readonly route = inject(ActivatedRoute);

  private readonly router = inject(Router);

  readonly change = inject(NotaryChangeContextService);

  private readonly notariesApiService = inject(NotariesApiService);

  private readonly queryParams = toSignal(this.route.queryParamMap, {
    initialValue: this.route.snapshot.queryParamMap,
  });

  readonly priceFilterEnabled = signal(false);

  readonly pageSize = NOTARY_PAGE_SIZE;

  readonly query = computed<NotarySearchQuery>(() => {
    const params = this.queryParams();

    const province = normalizeSearchText(params.get('province') ?? '');
    const priceParam = params.get('maximumPrice');
    const price = priceParam?.trim() ? Number(priceParam) : null;

    const page = Number(params.get('page') ?? '1');

    return {
      criteria: {
        name: normalizeSearchText(params.get('name') ?? ''),
        city: normalizeSearchText(params.get('city') ?? ''),
        province,
        maximumPrice:
          this.priceFilterEnabled() && price !== null && Number.isFinite(price) && price >= 0
            ? price
            : null,
      },
      sort: params.get('sort') === 'rating' ? 'rating' : 'name',
      page: Number.isSafeInteger(page) && page > 0 ? page : 1,
    };
  });

  readonly criteria = computed(() => this.query().criteria);

  readonly sort = computed(() => this.query().sort);

  readonly apiCriteria = computed<NotaryApiSearchCriteria>(
    () => {
      const criteria = this.criteria();

      return {
        name: criteria.name || null,
        city: isPostalCode(criteria.city) ? null : criteria.city || null,
        province: criteria.province || null,
      };
    },
    {
      equal: (previous, current) =>
        previous.name === current.name &&
        previous.city === current.city &&
        previous.province === current.province,
    },
  );

  // Les critères de l'URL déclenchent la recherche, sans nouvel appel lors du tri ou de la pagination.
  readonly state = toSignal(
    toObservable(this.apiCriteria).pipe(
      switchMap((criteria) =>
        this.notariesApiService.search(criteria).pipe(
          map((items): NotaryDirectoryState => ({ status: 'success', items })),
          catchError((error) => {
            console.error('Erreur lors de la recherche des notaires', error);
            return of<NotaryDirectoryState>({ status: 'error', items: [] });
          }),
          startWith<NotaryDirectoryState>({ status: 'loading', items: [] }),
        ),
      ),
    ),
    { initialValue: INITIAL_NOTARY_DIRECTORY_STATE },
  );

  readonly provincesError = signal(false);

  readonly provinces = toSignal(
    this.notariesApiService.getProvinces().pipe(
      catchError((error) => {
        console.error('Erreur lors de la récupération des provinces', error);
        this.provincesError.set(true);
        return of([]);
      }),
    ),
    { initialValue: [] },
  );

  readonly filteredNotaries = computed(() => {
    const criteria = this.criteria();

    let items = this.state().items.filter((notary) => this.change.canChoose(notary.id));

    if (isPostalCode(criteria.city)) {
      items = items.filter((notary) => notary.postalCode?.trim() === criteria.city);
    }

    if (criteria.maximumPrice !== null) {
      const maximumPrice = criteria.maximumPrice;

      items = items.filter(
        (notary) =>
          typeof notary.indicativePrice === 'number' &&
          Number.isFinite(notary.indicativePrice) &&
          notary.indicativePrice >= 0 &&
          notary.indicativePrice <= maximumPrice,
      );
    }

    if (this.sort() === 'rating') {
      items.sort((first, second) => this.getRating(second.rating) - this.getRating(first.rating));
    }

    return items;
  });

  readonly hasRatings = computed(() =>
    this.state().items.some((notary) => this.getRating(notary.rating) >= 0),
  );

  readonly totalItems = computed(() => this.filteredNotaries().length);

  readonly totalPages = computed(() => Math.ceil(this.totalItems() / this.pageSize));

  readonly page = computed(() => Math.min(this.query().page, Math.max(1, this.totalPages())));

  readonly notaries = computed(() => {
    const start = (this.page() - 1) * this.pageSize;

    return this.filteredNotaries().slice(start, start + this.pageSize);
  });

  readonly loading = computed(() => this.state().status === 'loading');

  readonly loaded = computed(() => this.state().status === 'success');

  readonly hasError = computed(() => this.state().status === 'error');

  readonly hasActiveFilters = computed(() => {
    const criteria = this.criteria();

    return Boolean(
      criteria.name || criteria.city || criteria.province || criteria.maximumPrice !== null,
    );
  });

  onSearch(criteria: NotarySearchCriteria): void {
    this.navigate({
      criteria,
      sort: this.sort(),
      page: 1,
    });
  }

  onReset(): void {
    this.navigate({
      criteria: { ...DEFAULT_NOTARY_SEARCH },
      sort: 'name',
      page: 1,
    });
  }

  onSortChange(value: string): void {
    const sort: NotarySort = value === 'rating' ? 'rating' : 'name';

    this.navigate({
      criteria: this.criteria(),
      sort,
      page: 1,
    });
  }

  onPaginationChange(event: PaginationState): void {
    if (event.page < 1 || event.page > this.totalPages() || this.loading()) {
      return;
    }

    this.navigate({
      criteria: this.criteria(),
      sort: this.sort(),
      page: event.page,
    });
  }

  openProfile(notaryId: string): void {
    if (!notaryId.trim() || !this.change.canChoose(notaryId)) {
      return;
    }

    void this.router.navigate(['/notaires', notaryId], {
      queryParamsHandling: 'preserve',
    });
  }

  private navigate(query: NotarySearchQuery): void {
    const criteria = query.criteria;

    void this.router.navigate([], {
      relativeTo: this.route,
      queryParamsHandling: 'merge',
      queryParams: {
        name: criteria.name || null,
        city: criteria.city || null,
        province: criteria.province || null,
        maximumPrice: criteria.maximumPrice,
        sort: query.sort === 'name' ? null : query.sort,
        page: query.page === 1 ? null : query.page,
      },
    });
  }

  private getRating(value: number | null | undefined): number {
    return typeof value === 'number' && Number.isFinite(value) && value >= 0 && value <= 5
      ? value
      : -1;
  }
}
