/** Souscription active de l'agence (seul le statut `ACTIVE` est renvoyé). */
export interface AgencySubscriptionPlan {
  status: 'ACTIVE';
  planName: string;
  /** Durée de la formule en jours, `null` si elle n'est pas renseignée. */
  durationDays: number | null;
  /** Dates ISO (« 2026-12-04 »), `null` si elles ne sont pas renseignées. */
  startDate: string | null;
  endDate: string | null;
}

/** Contrat de `GET /api/gestion/agence/abonnement` (consultation seule, sans facturation). */
export interface AgencySubscription {
  /** `null` si aucun membre de l'agence n'a de souscription active. */
  subscription: AgencySubscriptionPlan | null;
  listingLimit: number;
  publishedListingsCount: number;
  agentsCount: number;
}
