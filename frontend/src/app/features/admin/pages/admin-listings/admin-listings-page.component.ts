import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import {
  Observable,
  Subject,
  catchError,
  debounceTime,
  distinctUntilChanged,
  map,
  of,
  switchMap,
  tap,
} from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';
import type { PaginationState } from '../../../../shared/ui/pagination/pagination.model';
import { AdminListingDetailDialogComponent } from '../../components/admin-listing-detail-dialog/admin-listing-detail-dialog.component';
import { AdminCountersStore } from '../../data-access/admin-counters.store';
import { AdminListingsApiService } from '../../data-access/admin-listings-api.service';
import type {
  AdminListingReportFilter,
  AdminListingStateFilter,
  AdminListingSummary,
  AdminListingsFilters,
  AdminListingsPage,
} from '../../models/admin-listings.model';
import type { ReportedListingsCounters } from '../../models/admin-moderation.model';
import { AdminReportedListingsPageComponent } from '../admin-reported-listings/admin-reported-listings-page.component';
import { formatDateTime, formatLocation, moderationErrorKey } from '../admin-moderation-view';
import {
  ADMIN_ALL_LISTINGS_DEBOUNCE_MS,
  ADMIN_ALL_LISTINGS_PAGE_SIZE,
  ADMIN_LISTING_REPORT_FILTERS,
  ADMIN_LISTING_STATES,
  defaultAdminListingsFilters,
  hasActiveListingFilters,
  isListingNotFoundError,
  resolveListingThumb,
} from './admin-listings-view';

type LoadResult = { page: AdminListingsPage } | { errorKey: string };
export type AdminListingsTab = 'all' | 'reported';

interface Notice {
  readonly key: string;
  readonly params: Record<string, string>;
}

/**
 * Page administrateur « Toutes les annonces » (KAN-450) :
 * recherche, filtres par état, agence et signalement, pagination côté base et suppression
 * directe avec modale de confirmation sans signalement préalable.
 */
@Component({
  selector: 'app-admin-listings-page',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    AlertComponent,
    ConfirmDialogComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    PaginationComponent,
    AdminListingDetailDialogComponent,
    AdminReportedListingsPageComponent,
  ],
  templateUrl: './admin-listings-page.component.html',
  styleUrl: './admin-listings-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminListingsPageComponent {
  private readonly api = inject(AdminListingsApiService);
  private readonly countersStore = inject(AdminCountersStore, { optional: true });
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly states = ADMIN_LISTING_STATES;
  readonly reportFilters = ADMIN_LISTING_REPORT_FILTERS;

  readonly activeTab = signal<AdminListingsTab>('all');
  readonly reportedPendingCount = signal<number | null>(null);
  readonly inspectedBienId = signal<number | null>(null);
  readonly queryText = signal('');
  readonly filters = signal<AdminListingsFilters>(defaultAdminListingsFilters());
  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly announcement = signal<Notice | null>(null);
  readonly pageData = signal<AdminListingsPage>({
    items: [],
    totalCount: 0,
    page: 1,
    pageSize: ADMIN_ALL_LISTINGS_PAGE_SIZE,
    totalPages: 1,
    agences: [],
  });

  readonly listingToDelete = signal<AdminListingSummary | null>(null);
  readonly deleteReason = signal('');
  readonly deleting = signal(false);
  readonly deleteErrorKey = signal<string | null>(null);

  readonly currentLang = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly listings = computed(() => this.pageData().items);
  readonly agencies = computed(() => this.pageData().agences);
  readonly reportedBadgeCount = computed(
    () => this.reportedPendingCount() ?? this.countersStore?.counters()?.annoncesSignalees ?? 0,
  );
  readonly hasActiveFilters = computed(() => hasActiveListingFilters(this.filters()));
  readonly deleteDialogParams = computed(() => {
    const target = this.listingToDelete();
    return {
      title: target?.titre || target?.reference || '',
      ref: target?.reference ?? '',
    };
  });

  private readonly typedQueries = new Subject<string>();
  private readonly reloadCounter = signal(0);
  private readonly request = computed(() => ({
    filters: this.filters(),
    attempt: this.reloadCounter(),
  }));

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      const tab = params.get('tab') === 'reported' ? 'reported' : 'all';
      this.activeTab.set(tab);
    });

    this.typedQueries
      .pipe(
        debounceTime(ADMIN_ALL_LISTINGS_DEBOUNCE_MS),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe((query) =>
        this.filters.update((current) => ({ ...current, query: query.trim(), page: 1 })),
      );

    toObservable(this.request)
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.errorKey.set(null);
        }),
        switchMap(({ filters }) => this.load(filters)),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.applyResult(result));
  }

  setActiveTab(tab: AdminListingsTab): void {
    if (this.activeTab() === tab) {
      return;
    }
    this.activeTab.set(tab);
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { tab: tab === 'reported' ? 'reported' : null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  onReportedCountersChanged(counters: ReportedListingsCounters): void {
    this.reportedPendingCount.set(counters.aExaminer);
  }

  openReportedDetail(bienId: number): void {
    this.announcement.set(null);
    this.inspectedBienId.set(bienId);
  }

  closeReportedDetail(): void {
    this.inspectedBienId.set(null);
  }

  onReportedListingRemoved(event: { readonly title: string }): void {
    this.inspectedBienId.set(null);
    this.announcement.set({
      key: 'admin.reportedListings.notices.removed',
      params: { title: event.title },
    });
    this.countersStore?.refresh();
    this.retry();
  }

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.queryText.set(value);
    this.typedQueries.next(value);
  }

  onStateChange(event: Event): void {
    const etat = (event.target as HTMLSelectElement).value as AdminListingStateFilter;
    this.filters.update((current) => ({ ...current, etat, page: 1 }));
  }

  onAgencyChange(event: Event): void {
    const raw = (event.target as HTMLSelectElement).value;
    const agenceId = raw ? Number(raw) : null;
    this.filters.update((current) => ({ ...current, agenceId, page: 1 }));
  }

  onReportFilterChange(event: Event): void {
    const signalement = (event.target as HTMLSelectElement).value as AdminListingReportFilter;
    this.filters.update((current) => ({ ...current, signalement, page: 1 }));
  }

  resetFilters(): void {
    this.queryText.set('');
    this.filters.set(defaultAdminListingsFilters());
  }

  onPaginationChange(state: PaginationState): void {
    this.filters.update((current) => ({
      ...current,
      page: state.page,
      pageSize: state.pageSize,
    }));
  }

  retry(): void {
    this.reloadCounter.update((n) => n + 1);
  }

  askDelete(item: AdminListingSummary): void {
    this.announcement.set(null);
    this.deleteErrorKey.set(null);
    this.deleteReason.set('');
    this.listingToDelete.set(item);
  }

  cancelDelete(): void {
    if (this.deleting()) {
      return;
    }
    this.listingToDelete.set(null);
    this.deleteReason.set('');
    this.deleteErrorKey.set(null);
  }

  onReasonInput(event: Event): void {
    this.deleteReason.set((event.target as HTMLTextAreaElement).value);
    this.deleteErrorKey.set(null);
  }

  confirmDelete(): void {
    const target = this.listingToDelete();
    if (!target || this.deleting()) {
      return;
    }

    this.deleting.set(true);
    this.deleteErrorKey.set(null);
    this.api
      .deleteListing(target.bienId, this.deleteReason())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deleting.set(false);
          this.listingToDelete.set(null);
          this.deleteReason.set('');
          this.announcement.set({
            key: 'admin.allListings.notices.deleted',
            params: { title: target.titre || target.reference },
          });
          this.countersStore?.refresh();
          this.retry();
        },
        error: (error: unknown) => {
          this.deleting.set(false);
          this.deleteErrorKey.set(moderationErrorKey(error));
          if (isListingNotFoundError(error)) {
            this.retry();
          }
        },
      });
  }

  thumbUrl(item: AdminListingSummary): string | null {
    return resolveListingThumb(item.imageUrl);
  }

  isPublicListing(item: AdminListingSummary): boolean {
    return item.etat !== 'brouillon' && item.etat !== 'retiree';
  }

  listingRoute(item: AdminListingSummary): readonly (string | number)[] {
    return ['/properties', item.bienId];
  }

  onRowClick(event: MouseEvent, item: AdminListingSummary): void {
    if (!this.isPublicListing(item)) {
      return;
    }

    const target = event.target as HTMLElement | null;
    if (target?.closest('a, button, input, select, textarea')) {
      return;
    }

    void this.router.navigate(this.listingRoute(item));
  }

  locationText(item: AdminListingSummary): string {
    return formatLocation(item.localite, item.codePostal);
  }

  dateTime(iso: string | null): string | null {
    return formatDateTime(iso, this.currentLang());
  }

  private load(filters: AdminListingsFilters): Observable<LoadResult> {
    return this.api.getListings(filters).pipe(
      map((page): LoadResult => ({ page })),
      catchError((error: unknown) => of<LoadResult>({ errorKey: moderationErrorKey(error) })),
    );
  }

  private applyResult(result: LoadResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
      this.pageData.update((current) => ({ ...current, items: [], totalCount: 0, totalPages: 1 }));
    } else {
      this.pageData.set(result.page);
    }
  }
}
