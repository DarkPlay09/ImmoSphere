import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';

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
  /** Message de confirmation annoncé aux lecteurs d'écran après publication ou modification. */
  readonly feedbackKey = signal<string | null>(null);
  /** Avis sélectionné pour la fenêtre de réponse / modification ; `null` si fermée. */
  readonly activeReview = signal<AgencyReview | null>(null);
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
    this.feedbackKey.set(null);
    this.activeReview.set(review);
  }

  closeReplyDialog(): void {
    this.activeReview.set(null);
  }

  onReplySaved(event: { reply: AgencyReviewReply; mode: 'create' | 'edit' }): void {
    this.activeReview.set(null);
    this.feedbackKey.set(
      event.mode === 'edit'
        ? `${REVIEWS_KEYS}.replyDialog.updatedSuccess`
        : `${REVIEWS_KEYS}.replyDialog.publishedSuccess`,
    );
    this.retry();
  }

  onReviewListStale(): void {
    this.retry();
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
