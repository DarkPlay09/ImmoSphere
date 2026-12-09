import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';
import type { PaginationState } from '../../../../shared/ui/pagination/pagination.model';
import { AdminReviewDetailDialogComponent } from '../../components/admin-review-detail-dialog/admin-review-detail-dialog.component';
import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type {
  DeleteReviewResult,
  ReportedReviewSummary,
  ReportedReviewTab,
  ReportedReviewsFilters,
  ReportedReviewsPage,
} from '../../models/admin-moderation.model';
import { adminFullName, adminInitials } from '../admin-administrators/admin-administrators-view';
import {
  formatDateTime,
  moderationErrorKey,
  reasonLabelKey,
  starSlots,
} from '../admin-moderation-view';

export const ADMIN_REVIEWS_SEARCH_DEBOUNCE_MS = 300;
export const ADMIN_REVIEWS_PAGE_SIZE = 10;

type LoadResult = { page: ReportedReviewsPage } | { errorKey: string };

interface Announcement {
  readonly key: string;
  readonly params: Record<string, string>;
}

/**
 * Page « Avis signalés » (UC 34, US 34.1 à 34.3, maquettes 324:8025 et 377:1585) :
 * recherche, onglets À examiner / Supprimés avec compteurs, pile de cartes d'avis et modale de suppression.
 */
@Component({
  selector: 'app-admin-reported-reviews-page',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    AvatarComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    PaginationComponent,
    AdminReviewDetailDialogComponent,
  ],
  templateUrl: './admin-reported-reviews-page.component.html',
  styleUrl: './admin-reported-reviews-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminReportedReviewsPageComponent {
  private readonly api = inject(AdminModerationApiService);
  private readonly translate = inject(TranslateService);

  readonly queryText = signal('');
  readonly filters = signal<ReportedReviewsFilters>({
    query: '',
    statut: 'a_examiner',
    page: 1,
    pageSize: ADMIN_REVIEWS_PAGE_SIZE,
  });
  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly announcement = signal<Announcement | null>(null);
  readonly selectedAvisId = signal<number | null>(null);
  readonly pageData = signal<ReportedReviewsPage>({
    items: [],
    totalCount: 0,
    page: 1,
    pageSize: ADMIN_REVIEWS_PAGE_SIZE,
    totalPages: 1,
    compteurs: { aExaminer: 0, supprimes: 0 },
  });

  readonly currentLang = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    { initialValue: this.translate.getCurrentLang() || 'fr' },
  );

  readonly reviews = computed(() => this.pageData().items);
  readonly counters = computed(() => this.pageData().compteurs);

  private readonly typedQueries = new Subject<string>();
  private readonly reloadCounter = signal(0);
  private readonly request = computed(() => ({
    filters: this.filters(),
    attempt: this.reloadCounter(),
  }));

  constructor() {
    this.typedQueries
      .pipe(debounceTime(ADMIN_REVIEWS_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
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

  setTab(statut: ReportedReviewTab): void {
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

  openReview(avisId: number): void {
    this.announcement.set(null);
    this.selectedAvisId.set(avisId);
  }

  closeReview(): void {
    this.selectedAvisId.set(null);
  }

  onReviewDeleted(event: { readonly result: DeleteReviewResult; readonly profileName: string }): void {
    this.selectedAvisId.set(null);
    const avg = event.result.nouvelleNoteMoyenne;
    this.announcement.set(
      avg !== null
        ? {
            key: 'admin.reportedReviews.notices.deletedWithAverage',
            params: { profile: event.profileName, average: avg.toFixed(1) },
          }
        : {
            key: 'admin.reportedReviews.notices.deleted',
            params: { profile: event.profileName },
          },
    );
    this.retry();
  }

  authorName(item: ReportedReviewSummary): string {
    return adminFullName({ prenom: item.auteurPrenom, nom: item.auteurNom });
  }

  authorInitials(item: ReportedReviewSummary): string {
    return adminInitials({ prenom: item.auteurPrenom, nom: item.auteurNom });
  }

  stars(note: number): readonly boolean[] {
    return starSlots(note);
  }

  reasonKey(code: string): string {
    return reasonLabelKey(code);
  }

  dateTime(iso: string): string | null {
    return formatDateTime(iso, this.currentLang());
  }

  private load(filters: ReportedReviewsFilters): Observable<LoadResult> {
    return this.api.getReportedReviews(filters).pipe(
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
