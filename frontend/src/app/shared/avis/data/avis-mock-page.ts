import { Avis, AvisPage, RatingCount } from '../models/avis.model';
import { MAX_RATING } from '../utils/avis-rating';

/** Arrondi de la note moyenne à une décimale (à mi-chemin, le back arrondit au pair : les jeux de test évitent ce cas). */
const AVERAGE_PRECISION_FACTOR = 10;

/**
 * Calcule une page d'avis comme `GET /api/agences/{agenceId}/avis` :
 * tri du plus récent au plus ancien (puis par identifiant), agrégats sur tous les avis, découpage en pages.
 * Sert uniquement aux tests, pour simuler l'API ; aucune validation de la pagination (rôle du back).
 */
export function buildAvisPage(reviews: readonly Avis[], page: number, pageSize: number): AvisPage {
  const sorted = [...reviews].sort(
    (a, b) => Date.parse(b.publishedAt) - Date.parse(a.publishedAt) || b.id - a.id,
  );
  const start = (page - 1) * pageSize;

  return {
    averageRating: averageOf(reviews),
    reviewCount: reviews.length,
    ratingDistribution: distributionOf(reviews),
    page,
    pageSize,
    reviews: sorted.slice(start, start + pageSize),
  };
}

function averageOf(reviews: readonly Avis[]): number | null {
  if (reviews.length === 0) {
    return null;
  }
  const total = reviews.reduce((sum, avis) => sum + avis.rating, 0);
  return Math.round((total / reviews.length) * AVERAGE_PRECISION_FACTOR) / AVERAGE_PRECISION_FACTOR;
}

function distributionOf(reviews: readonly Avis[]): RatingCount[] {
  return Array.from({ length: MAX_RATING }, (_, index) => {
    const rating = MAX_RATING - index;
    return { rating, count: reviews.filter((avis) => avis.rating === rating).length };
  });
}
