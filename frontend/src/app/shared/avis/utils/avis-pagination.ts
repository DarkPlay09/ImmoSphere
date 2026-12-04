import { Avis, AvisPage } from '../models/avis.model';

/** Vrai s'il reste des avis après la page reçue (bouton « Voir plus d'avis »). */
export function hasMoreReviews({ page, pageSize, reviewCount }: Pick<AvisPage, 'page' | 'pageSize' | 'reviewCount'>): boolean {
  return page * pageSize < reviewCount;
}

/**
 * Ajoute la page suivante aux avis affichés. Un avis publié entre deux chargements décale
 * la pagination : les avis déjà affichés qui reviennent dans la page suivante sont ignorés.
 */
export function appendReviews<T extends Avis>(current: readonly T[], next: readonly T[]): T[] {
  const displayedIds = new Set(current.map((avis) => avis.id));
  return [...current, ...next.filter((avis) => !displayedIds.has(avis.id))];
}
