import { RatingCount } from '../../../../shared/avis/models/avis.model';
import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { DistributionRow, toDistributionRows } from '../../../../shared/avis/utils/avis-rating';
import { getMonogram } from '../../../../shared/utils/profile-initials';
import { AgencyReviewSale } from '../../models/agency-reviews.model';

export const REVIEWS_KEYS = 'agencyManagement.reviews';

/** Ligne de la répartition des notes, avec ses libellés traduits. */
export interface ReviewDistributionRow extends DistributionRow {
  labelKey: string;
  /** Niveau sans avis : estompé comme dans la maquette. */
  empty: boolean;
}

/** Initiales de l'auteur : deux premiers mots qui contiennent des lettres (« Marie D. » → « MD »). */
export function reviewInitials(authorName: string): string {
  return getMonogram(authorName);
}

/** Clé du badge de la vente liée à l'avis (« Vente d’appartement »). */
export function saleKey(sale: AgencyReviewSale): string {
  return `${REVIEWS_KEYS}.sale.${sale.propertyType}`;
}

/** Répartition de 5 à 1 étoiles, calculée comme sur la page publique des avis. */
export function distributionRows(distribution: readonly RatingCount[], reviewCount: number): ReviewDistributionRow[] {
  return toDistributionRows(distribution, reviewCount).map((row) => ({
    ...row,
    labelKey: pluralKey(`${REVIEWS_KEYS}.summary.distributionRow`, row.count),
    empty: row.count === 0,
  }));
}

/** Message de l'état vide : aucun avis, ou aucun avis pour la recherche en cours. */
export function emptyStateKeys(query: string): { title: string; description: string } {
  const state = query.trim() === '' ? 'empty' : 'noResult';
  return { title: `${REVIEWS_KEYS}.${state}.title`, description: `${REVIEWS_KEYS}.${state}.description` };
}
