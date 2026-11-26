import { Avis } from '../models/avis.model';
import { appendReviews, hasMoreReviews } from './avis-pagination';

describe('hasMoreReviews', () => {
  it('indique qu’il reste des avis quand la page n’est pas la dernière', () => {
    expect(hasMoreReviews({ page: 1, pageSize: 10, reviewCount: 12 })).toBe(true);
  });

  it('indique la fin sur une dernière page incomplète', () => {
    expect(hasMoreReviews({ page: 2, pageSize: 10, reviewCount: 12 })).toBe(false);
  });

  it('indique la fin quand la dernière page est exactement remplie', () => {
    expect(hasMoreReviews({ page: 2, pageSize: 10, reviewCount: 20 })).toBe(false);
  });

  it('indique la fin quand tout tient sur une seule page', () => {
    expect(hasMoreReviews({ page: 1, pageSize: 10, reviewCount: 1 })).toBe(false);
  });

  it('indique la fin sans aucun avis', () => {
    expect(hasMoreReviews({ page: 1, pageSize: 10, reviewCount: 0 })).toBe(false);
  });
});

describe('appendReviews', () => {
  const review = (id: number): Avis => ({
    id,
    authorName: 'Marie D.',
    rating: 5,
    comment: `Avis ${id}`,
    publishedAt: '2026-09-15T09:30:00Z',
  });

  it('ajoute les avis de la page suivante à la suite, dans l’ordre reçu', () => {
    expect(appendReviews([review(3), review(2)], [review(1)]).map((avis) => avis.id)).toEqual([3, 2, 1]);
  });

  it('ignore un avis déjà affiché (décalage dû à un avis publié entre deux pages)', () => {
    const result = appendReviews([review(3), review(2)], [review(2), review(1)]);

    expect(result.map((avis) => avis.id)).toEqual([3, 2, 1]);
  });

  it('renvoie les avis affichés si la page suivante est vide', () => {
    expect(appendReviews([review(1)], []).map((avis) => avis.id)).toEqual([1]);
  });
});
