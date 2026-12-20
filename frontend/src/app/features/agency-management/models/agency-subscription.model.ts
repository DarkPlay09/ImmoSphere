/** Statuts stables renvoyés par l'API pour la souscription. */
export type AgencySubscriptionStatus = 'ACTIVE' | 'CANCELLED';

/** Fonctionnalités incluses selon la formule active (A1, A3, A4). */
export interface SubscriptionFeatures {
  unlimitedListings: boolean;
  aiImageEditing: boolean;
  virtualTour360: boolean;
}

/** Statut synthétique retourné par `GET /api/abonnement/statut` pour tout compte connecté. */
export interface AccountSubscriptionStatus {
  isPremium: boolean;
  planName: string | null;
  features: SubscriptionFeatures;
  isAgencyMember: boolean;
  isAgencyManager: boolean;
}

/** Souscription active ou résiliée de l'agence ou du particulier. */
export interface AgencySubscriptionPlan {
  status: AgencySubscriptionStatus;
  planName: string;
  /** Durée de la formule en jours, `null` si elle n'est pas renseignée. */
  durationDays: number | null;
  /** Dates ISO (« 2026-12-04 »), `null` si elles ne sont pas renseignées. */
  startDate: string | null;
  endDate: string | null;
}

/** Formule disponible retournée par `/formules`. */
export interface AgencyAvailablePlan {
  id: number;
  name: string;
  durationDays: number | null;
  /** Limite d'annonces publiées actives ; `null` si annonces illimitées (Premium). */
  listingLimit: number | null;
  isCurrent: boolean;
  /** Prix de la période en euros, `null` s'il n'est pas renseigné (formule non souscriptible en ligne). */
  price: number | null;
  features?: SubscriptionFeatures;
}

/** Contrat de `GET .../formules`. */
export interface AgencyPlansCatalogue {
  plans: AgencyAvailablePlan[];
  /** Vrai si le serveur accepte un refus de paiement simulé (démonstration). */
  paymentSimulationEnabled: boolean;
}

/** Contrat de consultation et de mutation d'abonnement (agence ou particulier). */
export interface AgencySubscription {
  /** `null` s'il n'y a aucune souscription en cours (active ou résiliée). */
  subscription: AgencySubscriptionPlan | null;
  /** Limite d'annonces publiées actives ; `null` lorsque la formule Premium est active (illimité). */
  listingLimit: number | null;
  /** Limite gratuite de référence issue de la règle unique du quota (pour le comparatif). */
  freeListingLimit?: number;
  publishedListingsCount: number;
  agentsCount: number;
  features?: SubscriptionFeatures;
}
