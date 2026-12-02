export type AppointmentModificationStatus =
  'EnAttente' | 'Acceptee' | 'Refusee' | 'Expiree' | 'Annulee';

export interface AppointmentModification {
  id: number;
  rendezVousId: number;
  initiateurId: number;
  destinataireId: number;
  ancienneDisponibiliteId: number;
  nouvelleDisponibiliteId: number;
  ancienneDateHeureUtc: string;
  ancienneDureeMinutes: number;
  nouvelleDateHeureUtc: string;
  nouvelleDureeMinutes: number;
  creeLeUtc: string;
  expireLeUtc: string;
  statut: AppointmentModificationStatus;
  traiteeLeUtc: string | null;
}

export interface AppointmentModificationConsultation {
  modification: AppointmentModification;
  estInitiateur: boolean;
  peutRepondre: boolean;
}
