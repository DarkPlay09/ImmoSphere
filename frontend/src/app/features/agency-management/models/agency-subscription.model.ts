/** Statuts stables renvoyés par l'API pour la souscription de l'agence. */
export type AgencySubscriptionStatus = 'ACTIVE' | 'CANCELLED';

/** Souscription active ou résiliée de l'agence. */
export interface AgencySubscriptionPlan {
  status: AgencySubscriptionStatus;
  planName: string;
  /** Durée de la formule en jours, `null` si elle n'est pas renseignée. */
  durationDays: number | null;
  /** Dates ISO (« 2026-12-04 »), `null` si elles ne sont pas renseignées. */
  startDate: string | null;
  endDate: string | null;
}

/** Formule disponible retournée par `GET /api/gestion/agence/abonnement/formules`. */
export interface AgencyAvailablePlan {
  id: number;
  name: string;
  durationDays: number | null;
  listingLimit: number;
  isCurrent: boolean;
}

/** Contrat de `GET /api/gestion/agence/abonnement` et `POST /api/gestion/agence/abonnement/resiliation`. */
export interface AgencySubscription {
  /** `null` si aucun membre de l'agence n'a de souscription en cours (active ou résiliée). */
  subscription: AgencySubscriptionPlan | null;
  listingLimit: number;
  publishedListingsCount: number;
  agentsCount: number;
}
