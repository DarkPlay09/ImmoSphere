import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';
import type { PaginationState } from '../../../../shared/ui/pagination/pagination.model';
import { AdminListingDetailDialogComponent } from '../../components/admin-listing-detail-dialog/admin-listing-detail-dialog.component';
import { AdminCountersStore } from '../../data-access/admin-counters.store';
import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type {
  ReportedListingSummary,
  ReportedListingTab,
  ReportedListingsCounters,
  ReportedListingsFilters,
  ReportedListingsPage,
} from '../../models/admin-moderation.model';
import {
  formatDateTime,
  formatLocation,
  moderationErrorKey,
  reasonLabelKey,
} from '../admin-moderation-view';

export const ADMIN_LISTINGS_SEARCH_DEBOUNCE_MS = 300;
export const ADMIN_LISTINGS_PAGE_SIZE = 10;

type LoadResult = { page: ReportedListingsPage } | { errorKey: string };

interface Announcement {
  readonly key: string;
  readonly params: Record<string, string>;
}

/**
 * Page « Annonces signalées » (UC 33, US 33.1 à 33.3, maquettes 324:7477 et 377:1227) :
 * recherche, onglets À examiner / Retirées avec compteurs, tableau des annonces et modale de retrait.
 */
@Component({
  selector: 'app-admin-reported-listings-page',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    AlertComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    PaginationComponent,
    AdminListingDetailDialogComponent,
  ],
  templateUrl: './admin-reported-listings-page.component.html',
  styleUrl: './admin-reported-listings-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminReportedListingsPageComponent {
  private readonly api = inject(AdminModerationApiService);
  private readonly countersStore = inject(AdminCountersStore, { optional: true });
  private readonly router = inject(Router);
  private readonly translate = inject(TranslateService);

  readonly embedded = input(false);
  readonly countersChanged = output<ReportedListingsCounters>();

  readonly queryText = signal('');
  readonly filters = signal<ReportedListingsFilters>({
    query: '',
    statut: 'a_examiner',
    page: 1,
    pageSize: ADMIN_LISTINGS_PAGE_SIZE,
  });
  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly announcement = signal<Announcement | null>(null);
  readonly selectedBienId = signal<number | null>(null);
  readonly pageData = signal<ReportedListingsPage>({
    items: [],
    totalCount: 0,
    page: 1,
    pageSize: ADMIN_LISTINGS_PAGE_SIZE,
    totalPages: 1,
    compteurs: { aExaminer: 0, retirees: 0 },
  });

  readonly currentLang = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly listings = computed(() => this.pageData().items);
  readonly counters = computed(() => this.pageData().compteurs);

  private readonly typedQueries = new Subject<string>();
  private readonly reloadCounter = signal(0);
  private readonly request = computed(() => ({
    filters: this.filters(),
    attempt: this.reloadCounter(),
  }));

  constructor() {
    this.typedQueries
      .pipe(debounceTime(ADMIN_LISTINGS_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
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

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.queryText.set(value);
    this.typedQueries.next(value);
  }

  setTab(statut: ReportedListingTab): void {
    this.filters.update((current) => ({ ...current, statut, page: 1 }));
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

  openListing(bienId: number): void {
    this.announcement.set(null);
    this.selectedBienId.set(bienId);
  }

  closeListing(): void {
    this.selectedBienId.set(null);
  }

  onListingRemoved(event: { readonly title: string }): void {
    this.selectedBienId.set(null);
    this.announcement.set({
      key: 'admin.reportedListings.notices.removed',
      params: { title: event.title },
    });
    this.countersStore?.refresh();
    this.retry();
  }

  thumbUrl(item: ReportedListingSummary): string | null {
    return resolveApiImageUrl(item.imageUrl);
  }

  isPublicListing(item: ReportedListingSummary): boolean {
    return item.statut !== 'retiree';
  }

  listingRoute(item: ReportedListingSummary): readonly (string | number)[] {
    return ['/properties', item.bienId];
  }

  onRowClick(event: MouseEvent, item: ReportedListingSummary): void {
    if (!this.isPublicListing(item)) {
      return;
    }

    const target = event.target as HTMLElement | null;
    if (target?.closest('a, button, input, select, textarea')) {
      return;
    }

    void this.router.navigate(this.listingRoute(item));
  }

  locationText(item: ReportedListingSummary): string {
    return formatLocation(item.localite, item.codePostal);
  }

  reasonKey(code: string): string {
    return reasonLabelKey(code);
  }

  dateTime(iso: string): string | null {
    return formatDateTime(iso, this.currentLang());
  }

  private load(filters: ReportedListingsFilters): Observable<LoadResult> {
    return this.api.getReportedListings(filters).pipe(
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
      this.countersChanged.emit(result.page.compteurs);
    }
  }
}
