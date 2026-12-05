/** Onglets de la page « Rendez-vous » de l'agence (UC26, US 26.4 et 26.5). */
export type AgencyAppointmentTab = 'A_TRAITER' | 'A_VENIR' | 'PASSES' | 'ANNULES' | 'REFUSES';

/** Périodes proposées dans le filtre de date (maquette 336:3806). */
export type AgencyAppointmentPeriod = 'CETTE_SEMAINE' | 'CE_MOIS' | 'MOIS_PROCHAIN';

/** Critères de la liste des rendez-vous de l'agence. */
export interface AgencyAppointmentsFilters {
  query: string;
  tab: AgencyAppointmentTab;
  agentId: number | null;
  propertyId: number | null;
  period: AgencyAppointmentPeriod | null;
  page: number;
}

export const DEFAULT_AGENCY_APPOINTMENTS_FILTERS: AgencyAppointmentsFilters = {
  query: '',
  tab: 'A_TRAITER',
  agentId: null,
  propertyId: null,
  period: null,
  page: 1,
};

/** Bien concerné par le rendez-vous (la rue et le numéro peuvent être masqués si l'adresse est confidentielle). */
export interface AgencyAppointmentProperty {
  id: number;
  title: string;
  imageUrl: string | null;
  street: string | null;
  number: string | null;
  postalCode: string | null;
  city: string | null;
  price: number | null;
  livingArea: number | null;
  peb: string | null;
  transactionType: string;
}

/** Demandeur de la visite : uniquement les données affichées par la maquette. */
export interface AgencyAppointmentClient {
  firstName: string;
  lastName: string;
  phone: string | null;
  email: string | null;
}

/** Agent responsable du bien : nom et photo seulement. */
export interface AgencyAppointmentAgent {
  id: number;
  firstName: string;
  lastName: string;
  photoUrl: string | null;
}

/** Demande de visite ou rendez-vous de l'agence renvoyé par l'API. */
export interface AgencyAppointmentItem {
  id: number;
  dateTimeUtc: string;
  durationMinutes: number | null;
  status: string;
  hasPendingModification: boolean;
  isOwnListing: boolean;
  property: AgencyAppointmentProperty;
  client: AgencyAppointmentClient;
  agent: AgencyAppointmentAgent;
}

/** Compteurs des onglets et visites de la semaine, filtres hors statut appliqués. */
export interface AgencyAppointmentsCounts {
  pending: number;
  upcoming: number;
  past: number;
  cancelled: number;
  refused: number;
  upcomingThisWeek: number;
}

/** Choix d'une liste déroulante (biens ou agents). */
export interface AgencyAppointmentsOption {
  id: number;
  label: string;
}

/** Bien de l'agence présent dans le filtre « Tous les biens ». */
export interface AgencyAppointmentPropertyOption {
  id: number;
  title: string;
}

/** Réponse paginée de `GET /api/gestion/agence/rendez-vous`. */
export interface AgencyAppointmentsPage {
  items: AgencyAppointmentItem[];
  total: number;
  page: number;
  pageSize: number;
  counts: AgencyAppointmentsCounts;
  properties: AgencyAppointmentPropertyOption[];
}
