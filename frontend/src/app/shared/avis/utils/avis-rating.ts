import { RatingCount } from '../models/avis.model';

/** Note maximale d'un avis, et donc nombre d'étoiles affichées. */
export const MAX_RATING = 5;

/** Part d'étoile à partir de laquelle une demi-étoile, puis une étoile pleine, est affichée. */
const HALF_STAR_THRESHOLD = 0.25;
const FULL_STAR_THRESHOLD = 0.75;

const PERCENT = 100;

/** Seuils de la mention de réputation, du meilleur au moins bon (« Excellente réputation »…). */
const REPUTATION_THRESHOLDS: readonly { minRating: number; reputation: string }[] = [
  { minRating: 4.5, reputation: 'excellent' },
  { minRating: 4, reputation: 'veryGood' },
  { minRating: 3, reputation: 'good' },
  { minRating: 2, reputation: 'average' },
];
const LOWEST_REPUTATION = 'poor';

export type StarFill = 'full' | 'half' | 'empty';

/** Ligne de la répartition des notes, avec la part du niveau en pourcentage entier. */
export interface DistributionRow extends RatingCount {
  percent: number;
}

/** Remplissage des 5 étoiles : 4,3 → 4 pleines et une demie ; 3,8 → 4 pleines. */
export function toStarFills(rating: number): StarFill[] {
  return Array.from({ length: MAX_RATING }, (_, index): StarFill => {
    const rest = rating - index;
    if (rest >= FULL_STAR_THRESHOLD) {
      return 'full';
    }
    return rest >= HALF_STAR_THRESHOLD ? 'half' : 'empty';
  });
}

/**
 * Répartition des notes de 5 à 1, niveaux absents complétés par 0.
 * Sans avis, tous les pourcentages valent 0.
 */
export function toDistributionRows(distribution: readonly RatingCount[], reviewCount: number): DistributionRow[] {
  return Array.from({ length: MAX_RATING }, (_, index) => {
    const rating = MAX_RATING - index;
    const count = distribution.find((level) => level.rating === rating)?.count ?? 0;
    const percent = reviewCount > 0 ? Math.round((count / reviewCount) * PERCENT) : 0;
    return { rating, count, percent };
  });
}

/** Clé de traduction de la mention de réputation associée à une note moyenne. */
export function reputationKey(rating: number): string {
  const reputation =
    REPUTATION_THRESHOLDS.find(({ minRating }) => rating >= minRating)?.reputation ?? LOWEST_REPUTATION;
  return `avis.summary.reputation.${reputation}`;
}
