import { Avis } from '../models/avis.model';
import { buildAvisPage } from './avis-mock-page';

describe('buildAvisPage', () => {
  const review = (id: number, rating: number, publishedAt: string): Avis => ({
    id,
    authorName: 'Marie D.',
    rating,
    comment: `Avis ${id}`,
    publishedAt,
  });

  const reviews: Avis[] = [
    review(1, 5, '2026-07-10T08:00:00Z'),
    review(2, 4, '2026-09-20T08:00:00Z'),
    review(3, 4, '2026-08-05T08:00:00Z'),
    review(4, 4, '2026-09-20T08:00:00Z'),
  ];

  it('trie les avis du plus récent au plus ancien, puis par identifiant décroissant', () => {
    const page = buildAvisPage(reviews, 1, 10);

    expect(page.reviews.map((avis) => avis.id)).toEqual([4, 2, 3, 1]);
  });

  it('arrondit la note moyenne à une décimale', () => {
    // (5 + 5 + 4) / 3 = 4,666…
    const rated = [review(1, 5, '2026-07-10T08:00:00Z'), review(2, 5, '2026-07-11T08:00:00Z'), review(3, 4, '2026-07-12T08:00:00Z')];

    expect(buildAvisPage(rated, 1, 10).averageRating).toBe(4.7);
  });

  it('compte tous les avis et la répartition complète de 5 à 1, quelle que soit la page', () => {
    const page = buildAvisPage(reviews, 2, 3);

    expect(page.reviewCount).toBe(4);
    expect(page.ratingDistribution).toEqual([
      { rating: 5, count: 1 },
      { rating: 4, count: 3 },
      { rating: 3, count: 0 },
      { rating: 2, count: 0 },
      { rating: 1, count: 0 },
    ]);
  });

  it('renvoie une dernière page incomplète avec son numéro et sa taille', () => {
    const page = buildAvisPage(reviews, 2, 3);

    expect(page.page).toBe(2);
    expect(page.pageSize).toBe(3);
    expect(page.reviews.map((avis) => avis.id)).toEqual([1]);
  });

  it('renvoie une page vide au-delà de la dernière page', () => {
    expect(buildAvisPage(reviews, 3, 3).reviews).toEqual([]);
  });

  it('renvoie une note `null` et une répartition à 0 sans avis', () => {
    const page = buildAvisPage([], 1, 10);

    expect(page.averageRating).toBeNull();
    expect(page.reviewCount).toBe(0);
    expect(page.ratingDistribution.map((level) => level.count)).toEqual([0, 0, 0, 0, 0]);
    expect(page.reviews).toEqual([]);
  });
});
