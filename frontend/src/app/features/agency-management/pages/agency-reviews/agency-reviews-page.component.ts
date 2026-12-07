import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';

import { AvisReportDialogComponent } from '../../../../shared/avis/components/avis-report-dialog/avis-report-dialog.component';
import { AvisReportRequest } from '../../../../shared/avis/models/avis-report.model';
import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { appendReviews, hasMoreReviews } from '../../../../shared/avis/utils/avis-pagination';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { AgencyReviewCardComponent } from '../../components/agency-review-card/agency-review-card.component';
import { AgencyReviewReplyDialogComponent } from '../../components/agency-review-reply-dialog/agency-review-reply-dialog.component';
import { AgencyReviewsSummaryComponent } from '../../components/agency-reviews-summary/agency-reviews-summary.component';
import { AgencyProfileStore } from '../../data-access/agency-profile.store';
import { AgencyReviewsService } from '../../data-access/agency-reviews.service';
import { loadErrorKey } from '../../forms/agency-api-errors';
import {
  AgencyReview,
  AgencyReviewReply,
  AgencyReviewStatusFilter,
  AgencyReviewsPage,
} from '../../models/agency-reviews.model';
import {
  REVIEWS_KEYS,
  REVIEW_STATUS_TABS,
  emptyStateKeys,
} from './agency-reviews-view';

/** Délai après la dernière frappe avant d'interroger l'API, comme pour l'équipe. */
export const REVIEWS_SEARCH_DEBOUNCE_MS = 300;

type ReviewsResult = { page: AgencyReviewsPage } | { errorKey: string };

/**
 * Avis clients de l'agence (UC26 US 26.6 + UC23, maquette 336:4899) : note globale, répartition,
 * taux de réponse, onglets d'état, recherche traitée par l'API, liste paginée et réponse officielle.
 */
@Component({
  selector: 'app-agency-reviews-page',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    AgencyReviewCardComponent,
    AgencyReviewReplyDialogComponent,
    AgencyReviewsSummaryComponent,
    AvisReportDialogComponent,
  ],
  templateUrl: './agency-reviews-page.component.html',
  styleUrl: './agency-reviews-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyReviewsPageComponent {
  private readonly api = inject(AgencyReviewsService);
  private readonly profileStore = inject(AgencyProfileStore);
  private readonly session = inject(AuthSessionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly statusTabs = REVIEW_STATUS_TABS;

  /** Texte saisi, affiché tout de suite ; la recherche envoyée à l'API suit après le délai. */
  readonly queryText = signal('');
  readonly query = signal('');
  readonly status = signal<AgencyReviewStatusFilter>('tous');
  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  /** Message de confirmation annoncé aux lecteurs d'écran après publication, modification ou signalement. */
  readonly feedback = signal<{ key: string; tone: 'success' | 'neutral' } | null>(null);
  /** Avis sélectionné pour la fenêtre de réponse / modification ; `null` si fermée. */
  readonly activeReview = signal<AgencyReview | null>(null);
  /** Avis sélectionné pour la fenêtre de signalement (US 23.2) ; `null` si fermée. */
  readonly reportTarget = signal<AgencyReview | null>(null);
  /** Dernière page reçue : résumé, engagement, numéro de page et nombre de résultats. */
  readonly lastPage = signal<AgencyReviewsPage | null>(null);
  readonly reviews = signal<AgencyReview[]>([]);
  readonly loadingMore = signal(false);
  readonly loadMoreError = signal(false);

  readonly agencyName = computed(() => this.profileStore.profile()?.name ?? '');
  readonly managerName = computed(() => this.session.displayName() ?? '');
  readonly emptyKeys = computed(() => emptyStateKeys(this.query(), this.status()));
  readonly hasMore = computed(() => {
    const page = this.lastPage();
    return page !== null && hasMoreReviews({ ...page, reviewCount: page.resultCount });
  });
  readonly shownKey = computed(() => pluralKey(`${REVIEWS_KEYS}.list.shown`, this.lastPage()?.resultCount ?? 0));

  private readonly typedQueries = new Subject<string>();
  private readonly attempt = signal(0);
  private reportTriggerElement: HTMLElement | null = null;

  readonly submitAgencyReport = (request: AvisReportRequest) => {
    const target = this.reportTarget();
    return this.api.reportReview(target!.id, request);
  };
  private readonly request = computed(() => ({
    query: this.query(),
    status: this.status(),
    attempt: this.attempt(),
  }));

  constructor() {
    this.typedQueries
      .pipe(debounceTime(REVIEWS_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((query) => this.query.set(query.trim()));

    // switchMap : une recherche ou un changement d'onglet annule la requête précédente.
    toObservable(this.request)
      .pipe(
        tap(() => this.startLoading()),
        switchMap(({ query, status }) => this.load(query, 1, status)),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.showFirstPage(result));
  }

  onQueryInput(event: Event): void {
    const query = (event.target as HTMLInputElement).value;
    this.queryText.set(query);
    this.typedQueries.next(query);
  }

  selectStatus(status: AgencyReviewStatusFilter): void {
    if (this.status() === status) {
      return;
    }
    this.status.set(status);
  }

  tabCount(status: AgencyReviewStatusFilter): number | null {
    const page = this.lastPage();
    if (page === null) {
      return null;
    }
    if (status === 'sans_reponse') {
      return page.unansweredCount;
    }
    if (status === 'avec_reponse') {
      return page.answeredCount;
    }
    return page.reviewCount;
  }

  openReplyDialog(review: AgencyReview): void {
    this.feedback.set(null);
    this.activeReview.set(review);
  }

  closeReplyDialog(): void {
    this.activeReview.set(null);
  }

  onReplySaved(event: { reply: AgencyReviewReply; mode: 'create' | 'edit' }): void {
    this.activeReview.set(null);
    this.feedback.set({
      key:
        event.mode === 'edit'
          ? `${REVIEWS_KEYS}.replyDialog.updatedSuccess`
          : `${REVIEWS_KEYS}.replyDialog.publishedSuccess`,
      tone: 'success',
    });
    this.retry();
  }

  openReportDialog(review: AgencyReview): void {
    if (review.reportedByCurrentUser) {
      this.feedback.set({ key: 'reviewReport.errors.AVIS_ALREADY_REPORTED', tone: 'neutral' });
      return;
    }

    this.reportTriggerElement = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    this.feedback.set(null);
    this.reportTarget.set(review);
  }

  closeReportDialog(): void {
    this.reportTarget.set(null);
    this.restoreReportFocus();
  }

  onReviewReported(reviewId: number): void {
    this.reportTarget.set(null);
    this.markReviewReported(reviewId);
    this.feedback.set({ key: `${REVIEWS_KEYS}.reportDialog.reportedSuccess`, tone: 'success' });
    this.restoreReportFocus();
  }

  onReviewAlreadyReported(reviewId: number): void {
    this.markReviewReported(reviewId);
  }

  onReviewListStale(): void {
    this.retry();
  }

  private markReviewReported(reviewId: number): void {
    this.reviews.update((list) =>
      list.map((item) => (item.id === reviewId ? { ...item, reportedByCurrentUser: true } : item)),
    );
  }

  private restoreReportFocus(): void {
    const element = this.reportTriggerElement;
    this.reportTriggerElement = null;
    if (element && element.isConnected && !element.hasAttribute('disabled')) {
      queueMicrotask(() => element.focus({ preventScroll: true }));
    }
  }

  retry(): void {
    this.attempt.update((attempt) => attempt + 1);
  }

  /** « Afficher plus d'avis », et « Réessayer » après l'échec de la page suivante. */
  loadMore(): void {
    const current = this.lastPage();
    if (current === null || !this.hasMore() || this.loadingMore()) {
      return;
    }

    const query = this.query();
    const status = this.status();
    this.loadingMore.set(true);
    this.loadMoreError.set(false);
    this.load(query, current.page + 1, status)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        // Une nouvelle recherche ou un autre onglet a remplacé la liste pendant le chargement.
        if (query !== this.query() || status !== this.status()) {
          return;
        }
        this.loadingMore.set(false);
        if ('errorKey' in result) {
          this.loadMoreError.set(true);
        } else {
          this.lastPage.set(result.page);
          this.reviews.update((reviews) => appendReviews(reviews, result.page.reviews));
        }
      });
  }

  private load(query: string, page: number, status: AgencyReviewStatusFilter): Observable<ReviewsResult> {
    return this.api.getReviews(query, page, status).pipe(
      map((reviewsPage): ReviewsResult => ({ page: reviewsPage })),
      catchError((error: unknown) => of<ReviewsResult>({ errorKey: loadErrorKey(error, REVIEWS_KEYS) })),
    );
  }

  private startLoading(): void {
    this.loading.set(true);
    this.errorKey.set(null);
    this.loadingMore.set(false);
    this.loadMoreError.set(false);
  }

  private showFirstPage(result: ReviewsResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
      this.reviews.set([]);
      return;
    }
    this.lastPage.set(result.page);
    this.reviews.set(result.page.reviews);
  }
}
