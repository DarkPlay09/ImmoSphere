import type { CommercialStatus } from '../../../shared/properties/models/commercial-status.model';

export type AvailabilityStatus =
  'Libre' | 'ReserveProvisoirement' | 'Confirme' | 'Retire' | 'Incoherent';

export type AvailabilityCalendarView = 'week' | 'month';

export interface AvailabilitySlot {
  id: number;
  date: string;
  heureDebut: string;
  heureFin: string | null;
  dureeMinutes: number;
  etat: AvailabilityStatus;
  peutModifier: boolean;
  peutSupprimer: boolean;
  rendezVousId: number | null;
  nomClient: string | null;
  telephoneClient: string | null;
}

export interface PropertyAvailability {
  bienId: number;
  titre: string | null;
  prix: number | null;
  localite: string | null;
  codePostal: string | null;
  rue: string | null;
  numero: string | null;
  imagePrincipale: string | null;
  typeTransaction: string | null;
  nombreChambres: number | null;
  surfaceHabitable: number | null;
  peb: string | null;
  nomAnnonceur: string;
  statutPublication: string;
  etatCommercial: CommercialStatus | null;
  peutAjouter: boolean;
  visibleAuxClients: boolean;
  creneaux: AvailabilitySlot[];
}

export interface CreateAvailabilityRequest {
  date: string;
  heureDebut: string;
  heureFin: string;
}

export interface CalendarRange {
  start: string;
  end: string;
}

export function getAvailabilityStatusKey(status: AvailabilityStatus): string {
  const keys: Record<AvailabilityStatus, string> = {
    Libre: 'free',
    ReserveProvisoirement: 'pending',
    Confirme: 'confirmed',
    Retire: 'withdrawn',
    Incoherent: 'inconsistent',
  };

  return `propertyAvailability.states.${keys[status]}`;
}

export function getTodayKey(): string {
  const parts = new Intl.DateTimeFormat('en-GB', {
    timeZone: 'Europe/Brussels',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(new Date());

  const get = (type: string) => parts.find((part) => part.type === type)?.value;

  return `${get('year')}-${get('month')}-${get('day')}`;
}

export function parseCalendarDate(key: string): Date {
  return new Date(`${key}T00:00:00Z`);
}

export function toCalendarKey(date: Date): string {
  return date.toISOString().slice(0, 10);
}

export function addCalendarDays(key: string, days: number): string {
  const date = parseCalendarDate(key);

  date.setUTCDate(date.getUTCDate() + days);

  return toCalendarKey(date);
}

export function startOfCalendarWeek(key: string): string {
  const date = parseCalendarDate(key);
  const offset = (date.getUTCDay() + 6) % 7;

  return addCalendarDays(key, -offset);
}

export function getCalendarRange(anchor: string, view: AvailabilityCalendarView): CalendarRange {
  if (view === 'week') {
    const start = startOfCalendarWeek(anchor);

    return {
      start,
      end: addCalendarDays(start, 6),
    };
  }

  const firstDay = `${anchor.slice(0, 7)}-01`;
  const start = startOfCalendarWeek(firstDay);

  return {
    start,
    end: addCalendarDays(start, 41),
  };
}

export function timeToMinutes(time: string): number {
  const [hours, minutes] = time.split(':').map(Number);

  return hours * 60 + minutes;
}

export function formatSlotTime(time: string | null): string {
  return time?.slice(0, 5) ?? '—';
}
