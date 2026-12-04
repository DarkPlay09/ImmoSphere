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

/** Bien de la vente évaluée (UC13). */
export interface AgencyReviewSale {
  propertyType: AgencyReviewPropertyType;
  locality: string | null;
}

/** Avis reçu par l'agence : avis public (UC9) et vente évaluée, `null` si l'avis n'est lié à aucune vente. */
export interface AgencyReview extends Avis {
  sale: AgencyReviewSale | null;
}

/**
 * Page des avis de l'agence du gestionnaire. Le résumé porte sur tous les avis (non filtré),
 * `resultCount` sur les avis qui correspondent à la recherche.
 */
export interface AgencyReviewsPage extends AvisSummary {
  page: number;
  pageSize: number;
  resultCount: number;
  reviews: AgencyReview[];
}
