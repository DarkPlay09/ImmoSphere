import { Avis } from '../models/avis.model';

/**
 * Données de test des avis (les avis affichés viennent de l'API). Jeu sur plusieurs pages de 10 :
 * 12 avis, moyenne 52 / 12 = 4,33 arrondie à 4,3 (pas de moyenne à mi-chemin : son arrondi est une règle du back).
 */
export const MOCK_AVIS_SEVERAL_PAGES: readonly Avis[] = Array.from({ length: 12 }, (_, index) => ({
  id: 100 + index,
  authorName: `Auteur ${index + 1}`,
  // 6 × 5, 4 × 4 et 2 × 3 : 52 / 12 = 4,33
  rating: [5, 5, 5, 5, 5, 5, 4, 4, 4, 4, 3, 3][index]!,
  comment: `Avis de test n° ${index + 1}.`,
  publishedAt: `2026-0${1 + Math.floor(index / 2)}-1${index % 2}T09:00:00Z`,
}));
