import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { Observable, Subscription } from 'rxjs';

import { Avis, AvisPage, AvisSummary } from '../models/avis.model';
import { appendReviews, hasMoreReviews } from '../utils/avis-pagination';
import { AvisService } from './avis.service';

export type AvisLoadStatus = 'loading' | 'error' | 'ready';

/**
 * Avis paginés d'une agence ou du vendeur d'un bien : un seul chargement partagé entre la note et la liste.
 * Chaque page fournit sa sous-classe (`providers`) : la requête en cours est abandonnée quand la page est détruite.
 */
@Injectable()
export abstract class AvisPagedStore {
  protected readonly avisService = inject(AvisService);

  private ownerId: number | null = null;
  private request: Subscription | null = null;

  /** Dernière page reçue : porte les agrégats à jour et le numéro de page. */
  private readonly lastPage = signal<AvisPage | null>(null);

  /** État du premier chargement. */
  readonly status = signal<AvisLoadStatus>('loading');

  /** Avis affichés, toutes pages chargées confondues. */
  readonly reviews = signal<Avis[]>([]);

  readonly loadingMore = signal(false);

  /** Échec de la page suivante : les avis déjà affichés restent visibles. */
  readonly loadMoreError = signal(false);

  /** Note moyenne, nombre d'avis et répartition ; `null` tant que la première page n'est pas reçue. */
  readonly summary = computed((): AvisSummary | null => {
    const page = this.lastPage();
    return page && {
      averageRating: page.averageRating,
      reviewCount: page.reviewCount,
      ratingDistribution: page.ratingDistribution,
    };
  });

  readonly hasMore = computed(() => {
    const page = this.lastPage();
    return page !== null && hasMoreReviews(page);
  });

  constructor() {
    inject(DestroyRef).onDestroy(() => this.request?.unsubscribe());
  }

  /** Charge la première page (et abandonne la requête précédente). */
  load(ownerId: number): void {
    this.ownerId = ownerId;
    this.status.set('loading');
    this.lastPage.set(null);
    this.reviews.set([]);
    this.loadingMore.set(false);
    this.loadMoreError.set(false);

    this.fetch(
      1,
      (page) => {
        this.lastPage.set(page);
        this.reviews.set(page.reviews);
        this.status.set('ready');
      },
      () => this.status.set('error'),
    );
  }

  /** « Réessayer » après l'échec du premier chargement. */
  retry(): void {
    if (this.ownerId !== null) {
      this.load(this.ownerId);
    }
  }

  /** « Voir plus d'avis », et « Réessayer » après l'échec de la page suivante. Ignoré pendant un chargement. */
  loadMore(): void {
    const current = this.lastPage();
    if (current === null || !this.hasMore() || this.loadingMore()) {
      return;
    }

    this.loadingMore.set(true);
    this.loadMoreError.set(false);
    this.fetch(
      current.page + 1,
      (page) => {
        this.lastPage.set(page);
        this.reviews.update((reviews) => appendReviews(reviews, page.reviews));
        this.loadingMore.set(false);
      },
      () => {
        this.loadingMore.set(false);
        this.loadMoreError.set(true);
      },
    );
  }

  /** Marque localement un avis comme signalé sans le masquer ni recharger la liste. */
  markReported(avisId: number): void {
    this.reviews.update((reviews) =>
      reviews.map((avis) => (avis.id === avisId ? { ...avis, reportedByCurrentUser: true } : avis)),
    );
  }

  /** Requête d'une page d'avis du propriétaire (agence ou bien). */
  protected abstract fetchPage(ownerId: number, page: number): Observable<AvisPage>;

  private fetch(page: number, onPage: (page: AvisPage) => void, onError: () => void): void {
    this.request?.unsubscribe();
    this.request = this.fetchPage(this.ownerId!, page).subscribe({ next: onPage, error: onError });
  }
}
