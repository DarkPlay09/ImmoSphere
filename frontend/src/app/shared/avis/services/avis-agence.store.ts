import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';

import { Avis, AvisPage, AvisSummary } from '../models/avis.model';
import { appendReviews, hasMoreReviews } from '../utils/avis-pagination';
import { AvisService } from './avis.service';

export type AvisLoadStatus = 'loading' | 'error' | 'ready';

/**
 * Avis d'une agence pour sa page détaillée : un seul chargement partagé entre la note d'en-tête
 * et la section « Avis ». À fournir au niveau du composant de page (`providers`) :
 * la requête en cours est abandonnée quand la page est détruite.
 */
@Injectable()
export class AvisAgenceStore {
  private readonly avisService = inject(AvisService);

  private agenceId: number | null = null;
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

  /** Charge la première page d'une agence (et abandonne la requête précédente). */
  load(agenceId: number): void {
    this.agenceId = agenceId;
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
    if (this.agenceId !== null) {
      this.load(this.agenceId);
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

  private fetch(page: number, onPage: (page: AvisPage) => void, onError: () => void): void {
    this.request?.unsubscribe();
    this.request = this.avisService.getByAgence(this.agenceId!, page).subscribe({ next: onPage, error: onError });
  }
}
