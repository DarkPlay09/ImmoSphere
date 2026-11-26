import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';

import { Avis, AvisPage } from '../models/avis.model';
import { AvisAgenceStore } from './avis-agence.store';
import { AvisService } from './avis.service';

/** Requête reçue par le faux service ; le test choisit quand et comment elle répond. */
interface PendingRequest {
  agenceId: number;
  page: number;
  response: Subject<AvisPage>;
}

describe('AvisAgenceStore', () => {
  let store: AvisAgenceStore;
  let requests: PendingRequest[];

  const review = (id: number): Avis => ({
    id,
    authorName: `Auteur ${id}`,
    rating: 4,
    comment: `Avis ${id}`,
    publishedAt: '2026-09-15T09:30:00Z',
  });

  /** Page de 2 avis sur un total de 3 (2 pages). */
  const pageOf = (page: number, reviews: Avis[]): AvisPage => ({
    averageRating: 4,
    reviewCount: 3,
    ratingDistribution: [{ rating: 4, count: 3 }],
    page,
    pageSize: 2,
    reviews,
  });

  const lastRequest = (): PendingRequest => requests[requests.length - 1]!;

  const respond = (page: AvisPage): void => {
    lastRequest().response.next(page);
    lastRequest().response.complete();
  };

  const fail = (): void => lastRequest().response.error(new Error('réseau'));

  beforeEach(() => {
    requests = [];
    const avisServiceStub: Pick<AvisService, 'getByAgence'> = {
      getByAgence: (agenceId: number, page = 1) => {
        const response = new Subject<AvisPage>();
        requests.push({ agenceId, page, response });
        return response;
      },
    };

    TestBed.configureTestingModule({
      providers: [AvisAgenceStore, { provide: AvisService, useValue: avisServiceStub }],
    });
    store = TestBed.inject(AvisAgenceStore);
  });

  it('demande la première page de l’agence et passe en chargement', () => {
    store.load(7);

    expect(requests.map(({ agenceId, page }) => ({ agenceId, page }))).toEqual([{ agenceId: 7, page: 1 }]);
    expect(store.status()).toBe('loading');
    expect(store.summary()).toBeNull();
  });

  it('expose les avis et le résumé une fois la première page reçue', () => {
    store.load(7);
    respond(pageOf(1, [review(3), review(2)]));

    expect(store.status()).toBe('ready');
    expect(store.reviews().map((avis) => avis.id)).toEqual([3, 2]);
    expect(store.summary()).toEqual({
      averageRating: 4,
      reviewCount: 3,
      ratingDistribution: [{ rating: 4, count: 3 }],
    });
    expect(store.hasMore()).toBe(true);
  });

  it('passe en erreur si la première page ne se charge pas, puis réessaie la première page', () => {
    store.load(7);
    fail();

    expect(store.status()).toBe('error');
    expect(store.summary()).toBeNull();

    store.retry();

    expect(lastRequest().page).toBe(1);
    expect(store.status()).toBe('loading');

    respond(pageOf(1, [review(3), review(2)]));

    expect(store.status()).toBe('ready');
  });

  it('ne fait rien sur « Réessayer » avant le premier chargement', () => {
    store.retry();

    expect(requests).toEqual([]);
  });

  it('ajoute la page suivante aux avis affichés et s’arrête sur la dernière page', () => {
    store.load(7);
    respond(pageOf(1, [review(3), review(2)]));

    store.loadMore();

    expect(lastRequest().page).toBe(2);
    expect(store.loadingMore()).toBe(true);

    respond(pageOf(2, [review(1)]));

    expect(store.reviews().map((avis) => avis.id)).toEqual([3, 2, 1]);
    expect(store.loadingMore()).toBe(false);
    expect(store.hasMore()).toBe(false);
  });

  it('n’envoie qu’une requête en cas de double clic sur « Voir plus d’avis »', () => {
    store.load(7);
    respond(pageOf(1, [review(3), review(2)]));

    store.loadMore();
    store.loadMore();

    expect(requests).toHaveLength(2);
  });

  it('ne demande rien de plus quand il ne reste aucun avis ou avant la première page', () => {
    store.loadMore();
    expect(requests).toEqual([]);

    store.load(7);
    store.loadMore();
    expect(requests).toHaveLength(1);

    respond({ ...pageOf(1, [review(1)]), reviewCount: 1 });
    store.loadMore();
    expect(requests).toHaveLength(1);
  });

  it('garde les avis affichés si la page suivante échoue, puis la redemande', () => {
    store.load(7);
    respond(pageOf(1, [review(3), review(2)]));
    store.loadMore();
    fail();

    expect(store.status()).toBe('ready');
    expect(store.reviews().map((avis) => avis.id)).toEqual([3, 2]);
    expect(store.loadMoreError()).toBe(true);
    expect(store.loadingMore()).toBe(false);

    store.loadMore();

    expect(lastRequest().page).toBe(2);
    expect(store.loadMoreError()).toBe(false);
  });

  it('abandonne la requête en cours et repart de zéro pour une autre agence', () => {
    store.load(7);
    respond(pageOf(1, [review(3), review(2)]));
    store.loadMore();
    const pendingMore = lastRequest();

    store.load(8);

    expect(pendingMore.response.observed).toBe(false);
    expect(lastRequest()).toMatchObject({ agenceId: 8, page: 1 });
    expect(store.status()).toBe('loading');
    expect(store.reviews()).toEqual([]);
    expect(store.loadingMore()).toBe(false);
  });

  it('se désabonne de la requête en cours quand la page est détruite', () => {
    store.load(7);
    const pending = lastRequest();

    TestBed.resetTestingModule();

    expect(pending.response.observed).toBe(false);
  });
});
