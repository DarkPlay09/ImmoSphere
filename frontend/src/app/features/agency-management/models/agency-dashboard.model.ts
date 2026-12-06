import type { AgencyAppointmentItem } from './agency-appointments.model';
import type { AgencyListing } from './agency-listings.model';

/** Chiffres des quatre cartes du tableau de bord, calculés sur toute l'agence. */
export interface AgencyDashboardCounts {
  /** Annonces publiées. */
  activeListings: number;
  /** Annonces au statut brouillon. */
  drafts: number;
  /** Demandes de visite à venir en attente de confirmation. */
  pendingVisits: number;
  /** Demandes de modification de rendez-vous qui attendent la réponse d'un agent. */
  pendingModifications: number;
}

/**
 * Réponse de `GET /api/gestion/agence/tableau-de-bord` (US 26.9) : mêmes formes que les pages des annonces
 * et des rendez-vous, sans le téléphone ni l'e-mail du client.
 */
export interface AgencyDashboard {
  counts: AgencyDashboardCounts;
  pendingRequests: AgencyAppointmentItem[];
  listings: AgencyListing[];
}
