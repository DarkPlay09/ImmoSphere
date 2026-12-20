/**
 * Contrat de `GET /api/agences/{agenceId}/avis?page=&pageSize=` (UC9).
 *
 * Le front fixe ce format : le back doit renvoyer exactement ces champs.
 * Les avis d'une agence sont ceux reçus par ses agents
 * (`avis.id_utilisateur_evalue` → `utilisateur.id_agence`).
 */
export interface AvisPage extends AvisSummary {
  /** Numéro de la page renvoyée, à partir de 1. */
  page: number;
  pageSize: number;
  /** Avis de la page, du plus récent au plus ancien (puis par `id`). */
  reviews: Avis[];
}

/** Agrégats calculés par le back sur tous les avis, indépendamment de la page. */
export interface AvisSummary {
  /** Moyenne arrondie à une décimale, `null` sans avis. */
  averageRating: number | null;
  reviewCount: number;
  /** Toujours les 5 niveaux, de 5 à 1, avec `count: 0` pour un niveau sans avis. */
  ratingDistribution: RatingCount[];
}

export interface RatingCount {
  /** Nombre d'étoiles, de 1 à 5. */
  rating: number;
  count: number;
}

export interface AvisReply {
  text: string;
  publishedAt: string;
  modifiedAt?: string | null;
}

export interface Avis {
  id: number;
  /** « Prénom + initiale du nom » (« Marie D. ») : jamais d'e-mail ni d'identifiant. */
  authorName: string;
  /** Nombre entier d'étoiles, de 1 à 5. */
  rating: number;
  /** Texte libre de l'auteur, affiché tel quel (non traduit). */
  comment: string;
  /** Date ISO 8601 en UTC (« 2026-10-01T09:30:00Z »). */
  publishedAt: string;
  /** `true` uniquement si l'utilisateur connecté a déjà signalé cet avis. */
  reportedByCurrentUser?: boolean;
  /** Réponse officielle éventuelle du professionnel évalué. */
  reply?: AvisReply | null;
}
