export interface AppointmentResponse {
  id: number;
  bienId: number | null;
  titreBien: string | null;
  disponibiliteId: number | null;
  dateHeureUtc: string;
  dureeMinutes: number | null;
  statut: string | null;
  prenomDemandeur: string | null;
  nomDemandeur: string | null;
  prenomAnnonceur: string | null;
  nomAnnonceur: string | null;
  imagePrincipale: string | null;
  typeBien: string | null;
  localite: string | null;
  codePostal: string | null;
  rue: string | null;
  numero: string | null;
  modificationEnAttente: boolean;
}

export type AppointmentStatus = 'pending' | 'confirmed' | 'refused' | 'cancelled' | 'unknown';

export type AppointmentPeriod = 'upcoming' | 'past' | 'closed';

export type AppointmentDirection = 'sent' | 'received';

export interface Appointment extends AppointmentResponse {
  direction: AppointmentDirection;
}

export function getAppointmentStatus(status: string | null): AppointmentStatus {
  switch (status?.trim()) {
    case 'Proposé':
      return 'pending';
    case 'Accepté':
      return 'confirmed';
    case 'Refusé':
      return 'refused';
    case 'Annulé':
      return 'cancelled';
    default:
      return 'unknown';
  }
}

export function getAppointmentDayKey(value: string | Date): string | null {
  const date = new Date(value);

  if (Number.isNaN(date.getTime())) {
    return null;
  }

  const parts = new Intl.DateTimeFormat('en-CA', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    timeZone: 'Europe/Brussels',
  }).formatToParts(date);

  const year = parts.find((part) => part.type === 'year')?.value;
  const month = parts.find((part) => part.type === 'month')?.value;
  const day = parts.find((part) => part.type === 'day')?.value;

  return `${year}-${month}-${day}`;
}
