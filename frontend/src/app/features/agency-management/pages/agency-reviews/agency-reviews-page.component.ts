import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';

import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { appendReviews, hasMoreReviews } from '../../../../shared/avis/utils/avis-pagination';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AgencyReviewCardComponent } from '../../components/agency-review-card/agency-review-card.component';
import { AgencyReviewsSummaryComponent } from '../../components/agency-reviews-summary/agency-reviews-summary.component';
import { AgencyReviewsService } from '../../data-access/agency-reviews.service';
import { loadErrorKey } from '../../forms/agency-api-errors';
import { AgencyReview, AgencyReviewsPage } from '../../models/agency-reviews.model';
import { REVIEWS_KEYS, emptyStateKeys } from './agency-reviews-view';

/** Délai après la dernière frappe avant d'interroger l'API, comme pour l'équipe. */
export const REVIEWS_SEARCH_DEBOUNCE_MS = 300;

type ReviewsResult = { page: AgencyReviewsPage } | { errorKey: string };

/**
 * Avis clients de l'agence (UC26, US 26.6, maquette 336:4899) : note globale et répartition (identiques à la
 * page publique), recherche traitée par l'API, liste paginée avec « Afficher plus d'avis ».
 * Les onglets de réponse, le taux de réponse et les réponses relèvent de l'UC23 : non affichés.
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
    AgencyReviewsSummaryComponent,
  ],
  templateUrl: './agency-reviews-page.component.html',
  styleUrl: './agency-reviews-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyReviewsPageComponent {
  private readonly api = inject(AgencyReviewsService);
  private readonly destroyRef = inject(DestroyRef);

  /** Texte saisi, affiché tout de suite ; la recherche envoyée à l'API suit après le délai. */
  readonly queryText = signal('');
  readonly query = signal('');
  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  /** Dernière page reçue : résumé, numéro de page et nombre de résultats. */
  readonly lastPage = signal<AgencyReviewsPage | null>(null);
  readonly reviews = signal<AgencyReview[]>([]);
  readonly loadingMore = signal(false);
  readonly loadMoreError = signal(false);

  readonly emptyKeys = computed(() => emptyStateKeys(this.query()));
  readonly hasMore = computed(() => {
    const page = this.lastPage();
    return page !== null && hasMoreReviews({ ...page, reviewCount: page.resultCount });
  });
  readonly shownKey = computed(() => pluralKey(`${REVIEWS_KEYS}.list.shown`, this.lastPage()?.resultCount ?? 0));

  private readonly typedQueries = new Subject<string>();
  private readonly attempt = signal(0);
  private readonly request = computed(() => ({ query: this.query(), attempt: this.attempt() }));

  constructor() {
    this.typedQueries
      .pipe(debounceTime(REVIEWS_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((query) => this.query.set(query.trim()));

    // switchMap : une recherche plus récente annule la requête précédente.
    toObservable(this.request)
      .pipe(
        tap(() => this.startLoading()),
        switchMap(({ query }) => this.load(query, 1)),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.showFirstPage(result));
  }

  onQueryInput(event: Event): void {
    const query = (event.target as HTMLInputElement).value;
    this.queryText.set(query);
    this.typedQueries.next(query);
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
    this.loadingMore.set(true);
    this.loadMoreError.set(false);
    this.load(query, current.page + 1)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        // Une nouvelle recherche a remplacé la liste pendant le chargement : la page reçue est périmée.
        if (query !== this.query()) {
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

  private load(query: string, page: number): Observable<ReviewsResult> {
    return this.api.getReviews(query, page).pipe(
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
