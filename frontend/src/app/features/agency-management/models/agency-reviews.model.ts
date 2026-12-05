import { Avis, AvisSummary } from '../../../shared/avis/models/avis.model';

/** Codes stables du type du bien vendu, renvoyés par l'API (`GET /api/gestion/agence/avis`). */
export const AGENCY_REVIEW_PROPERTY_TYPES = [
  'MAISON',
  'APPARTEMENT',
  'STUDIO',
  'VILLA',
  'TERRAIN',
  'COMMERCE_BUREAU',
  'AUTRE',
] as const;

export type AgencyReviewPropertyType = (typeof AGENCY_REVIEW_PROPERTY_TYPES)[number];

/** Filtres d'état de réponse acceptés par l'API (`statut=tous|sans_reponse|avec_reponse`). */
export const AGENCY_REVIEW_STATUS_FILTERS = ['tous', 'sans_reponse', 'avec_reponse'] as const;

export type AgencyReviewStatusFilter = (typeof AGENCY_REVIEW_STATUS_FILTERS)[number];

/** Longueur maximale d'une réponse officielle, alignée sur la maquette et l'API. */
export const AGENCY_REVIEW_REPLY_MAX_LENGTH = 1000;

/** Bien de la vente évaluée (UC13). */
export interface AgencyReviewSale {
  propertyType: AgencyReviewPropertyType;
  locality: string | null;
}

/** Réponse officielle publiée par l'agence sous un avis client (UC23). */
export interface AgencyReviewReply {
  text: string;
  /** Nom officiel de l'agence. */
  authorName: string;
  /** Date ISO 8601 en UTC. */
  publishedAt: string;
  /** Date de dernière modification en UTC ; `null` si jamais modifiée. */
  updatedAt: string | null;
}

/** Avis reçu par l'agence : avis public (UC9), vente évaluée et réponse officielle éventuelle (UC23). */
export interface AgencyReview extends Avis {
  sale: AgencyReviewSale | null;
  reply: AgencyReviewReply | null;
}

/**
 * Page des avis de l'agence du gestionnaire. Le résumé et les chiffres d'engagement portent sur tous
 * les avis (non filtrés), `resultCount` sur les avis qui correspondent aux filtres en cours.
 */
export interface AgencyReviewsPage extends AvisSummary {
  answeredCount: number;
  unansweredCount: number;
  responseRate: number;
  page: number;
  pageSize: number;
  resultCount: number;
  reviews: AgencyReview[];
}
