import { HttpErrorResponse } from '@angular/common/http';

import {
  AppointmentStatusVisual,
  AppointmentVisualStatus,
  getAppointmentStatusVisual,
  resolveAppointmentVisualStatus,
} from '../../../../shared/appointments/appointment-status-visual';
import { toLocale } from '../../../../shared/utils/format-rating';
import { getMonogram } from '../../../../shared/utils/profile-initials';
import { apiErrorCode, loadErrorKey as managementLoadErrorKey } from '../../forms/agency-api-errors';
import {
  AgencyAppointmentItem,
  AgencyAppointmentProperty,
  AgencyAppointmentTab,
  AgencyAppointmentsCounts,
  AgencyAppointmentsFilters,
} from '../../models/agency-appointments.model';
import { formatPrice } from '../agency-listings/agency-listings-view';

const APPOINTMENTS_KEYS = 'agencyManagement.appointments';
export const BELGIUM_TIMEZONE = 'Europe/Brussels';

/** Paramètre d'URL qui ouvre le tiroir d'une demande à traiter (« Traiter la demande » du tableau de bord, US 26.9). */
export const APPOINTMENT_REQUEST_QUERY_PARAM = 'demande';
const MS_PER_DAY = 86_400_000;
const MS_PER_MINUTE = 60_000;

/** Libellés exacts renvoyés par le backend (`StatutsRendezVous`). */
export const APPOINTMENT_STATUS = {
  pending: 'Proposé',
  confirmed: 'Accepté',
  refused: 'Refusé',
  cancelled: 'Annulé',
} as const;

export interface AppointmentStatusBadge {
  key: string;
  modifier: AppointmentVisualStatus;
  visual: AppointmentStatusVisual;
}

export interface RelativeDayLabel {
  key: string;
  params?: Record<string, number>;
}

export function personFullName(firstName: string, lastName: string): string {
  return `${firstName} ${lastName}`.trim();
}

export function personInitials(firstName: string, lastName: string): string {
  return getMonogram(personFullName(firstName, lastName));
}

/** Date complète en heure belge (« Vendredi 16 octobre 2026 »). */
export function formatAppointmentFullDate(isoUtc: string, language: string | null | undefined): string {
  const formatted = new Intl.DateTimeFormat(toLocale(language), {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric',
    timeZone: BELGIUM_TIMEZONE,
  }).format(new Date(isoUtc));

  return capitalize(formatted);
}

/** Date courte en heure belge (« Mer. 21 oct. 2026 »). */
export function formatAppointmentShortDate(isoUtc: string, language: string | null | undefined): string {
  const formatted = new Intl.DateTimeFormat(toLocale(language), {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    timeZone: BELGIUM_TIMEZONE,
  }).format(new Date(isoUtc));

  return capitalize(formatted);
}

/** Plage horaire belge (« 14:30 — 15:00 ») ou heure de début si la durée est absente. */
export function formatAppointmentTimeRange(
  isoUtc: string,
  durationMinutes: number | null,
  language: string | null | undefined,
): string {
  const start = new Date(isoUtc);
  const formatter = new Intl.DateTimeFormat(toLocale(language), {
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
    timeZone: BELGIUM_TIMEZONE,
  });

  const startText = formatter.format(start);
  if (!durationMinutes || durationMinutes <= 0) {
    return startText;
  }

  const endText = formatter.format(new Date(start.getTime() + durationMinutes * MS_PER_MINUTE));
  return `${startText} — ${endText}`;
}

/** Délai relatif en jours par rapport à aujourd'hui (« Aujourd’hui », « Demain », « Dans 5 jours », « Passé »). */
export function relativeDayLabel(isoUtc: string, nowMs = Date.now()): RelativeDayLabel {
  const startDay = localDayNumber(new Date(isoUtc));
  const today = localDayNumber(new Date(nowMs));
  const diff = startDay - today;

  if (diff < 0) {
    return { key: `${APPOINTMENTS_KEYS}.relative.past` };
  }
  if (diff === 0) {
    return { key: `${APPOINTMENTS_KEYS}.relative.today` };
  }
  if (diff === 1) {
    return { key: `${APPOINTMENTS_KEYS}.relative.tomorrow` };
  }
  return { key: `${APPOINTMENTS_KEYS}.relative.inDays`, params: { count: diff } };
}

/** Adresse affichée sur la carte prioritaire (« Liège 4000 · Quai de la Meuse »). */
export function cardPropertyLocation(property: AgencyAppointmentProperty): string {
  const city = [property.city, property.postalCode].filter(Boolean).join(' ');
  return [city, property.street].filter(Boolean).join(' · ');
}

/** Adresse affichée dans le tiroir (« Quai de la Meuse 48, 4000 Liège » ; sans rue si confidentielle). */
export function drawerPropertyAddress(property: AgencyAppointmentProperty): string {
  const street = [property.street, property.number].filter(Boolean).join(' ');
  const city = [property.postalCode, property.city].filter(Boolean).join(' ');
  return [street, city].filter(Boolean).join(', ');
}

/** Sous-titre de la ligne du tableau (« Liège • 490 000 € »). */
export function tablePropertySubtitle(
  property: AgencyAppointmentProperty,
  language: string | null | undefined,
): string {
  const price = property.price !== null ? formatPrice(property.price, language) : null;
  return [property.city, price].filter(Boolean).join(' • ');
}

/** Ligne « PEB B · 94 m² » sous le prix de la carte prioritaire. */
export function cardPropertySpecs(
  property: AgencyAppointmentProperty,
  pebPrefix: string,
): string {
  const parts: string[] = [];
  if (property.peb) {
    parts.push(`${pebPrefix} ${property.peb}`);
  }
  if (property.livingArea !== null && property.livingArea > 0) {
    parts.push(`${Math.round(property.livingArea)} m²`);
  }
  return parts.join(' · ');
}

/** Badge de statut d'un rendez-vous, aligné sur la source unique des couleurs du calendrier (KAN-441). */
export function appointmentStatusBadge(
  appointment: AgencyAppointmentItem,
  nowMs = Date.now(),
): AppointmentStatusBadge {
  const isExpiredPending =
    appointment.status === APPOINTMENT_STATUS.pending && Date.parse(appointment.dateTimeUtc) <= nowMs;
  const modifier = resolveAppointmentVisualStatus(
    appointment.status,
    appointment.hasPendingModification,
    isExpiredPending,
  );
  const visual = getAppointmentStatusVisual(modifier);

  let key: string;
  if (modifier === 'modified') {
    key = `${APPOINTMENTS_KEYS}.status.modified`;
  } else if (isExpiredPending) {
    key = `${APPOINTMENTS_KEYS}.status.expired`;
  } else {
    key = `${APPOINTMENTS_KEYS}.status.${modifier}`;
  }

  return { key, modifier, visual };
}

/** Seul l'annonceur du bien peut confirmer ou refuser une demande en attente future (UC11). */
export function canTreatAppointment(appointment: AgencyAppointmentItem, nowMs = Date.now()): boolean {
  return (
    appointment.isOwnListing &&
    appointment.status === APPOINTMENT_STATUS.pending &&
    Date.parse(appointment.dateTimeUtc) > nowMs
  );
}

export function isPendingUpcoming(appointment: AgencyAppointmentItem, nowMs = Date.now()): boolean {
  return appointment.status === APPOINTMENT_STATUS.pending && Date.parse(appointment.dateTimeUtc) > nowMs;
}

export function appointmentTabCount(counts: AgencyAppointmentsCounts, tab: AgencyAppointmentTab): number {
  switch (tab) {
    case 'A_TRAITER':
      return counts.pending;
    case 'A_VENIR':
      return counts.upcoming;
    case 'PASSES':
      return counts.past;
    case 'ANNULES':
      return counts.cancelled;
    case 'REFUSES':
      return counts.refused;
  }
}

export function activeSlotsCount(counts: AgencyAppointmentsCounts): number {
  return counts.pending + counts.upcoming;
}

export function hasActiveAppointmentFilters(filters: AgencyAppointmentsFilters): boolean {
  return (
    filters.query.trim() !== '' ||
    filters.agentId !== null ||
    filters.propertyId !== null ||
    filters.period !== null
  );
}

export function tableSectionTitleKey(tab: AgencyAppointmentTab): string {
  switch (tab) {
    case 'A_TRAITER':
    case 'A_VENIR':
      return `${APPOINTMENTS_KEYS}.sections.upcoming`;
    case 'PASSES':
      return `${APPOINTMENTS_KEYS}.sections.past`;
    case 'ANNULES':
      return `${APPOINTMENTS_KEYS}.sections.cancelled`;
    case 'REFUSES':
      return `${APPOINTMENTS_KEYS}.sections.refused`;
  }
}

export function loadErrorKey(error: unknown): string {
  return managementLoadErrorKey(error, APPOINTMENTS_KEYS);
}

/** Clés de texte adaptées au rôle (agence complète pour le gestionnaire, biens de l'agent sinon). */
export function appointmentRoleCopy(isSimpleAgent: boolean) {
  return {
    description: `${APPOINTMENTS_KEYS}.${isSimpleAgent ? 'descriptionAgent' : 'description'}`,
    emptyTitle: `${APPOINTMENTS_KEYS}.${isSimpleAgent ? 'emptyAgent' : 'empty'}.title`,
    emptyDescription: `${APPOINTMENTS_KEYS}.${isSimpleAgent ? 'emptyAgent' : 'empty'}.description`,
    emptyPendingDescription: `${APPOINTMENTS_KEYS}.${isSimpleAgent ? 'emptyPendingAgent' : 'emptyPending'}.description`,
  };
}

export function treatmentErrorKey(error: unknown): string {
  if (error instanceof HttpErrorResponse && error.status === 0) {
    return `${APPOINTMENTS_KEYS}.errors.network`;
  }
  switch (apiErrorCode(error)) {
    case 'access_denied':
      return `${APPOINTMENTS_KEYS}.errors.forbidden`;
    case 'invalid_appointment_state':
      return `${APPOINTMENTS_KEYS}.errors.invalidState`;
    case 'slot_unavailable':
      return `${APPOINTMENTS_KEYS}.errors.slotUnavailable`;
    case 'appointment_not_found':
      return `${APPOINTMENTS_KEYS}.errors.notFound`;
    default:
      return `${APPOINTMENTS_KEYS}.errors.action`;
  }
}

function capitalize(value: string): string {
  return value ? value.charAt(0).toUpperCase() + value.slice(1) : value;
}

function localDayNumber(date: Date): number {
  const parts = new Intl.DateTimeFormat('en-CA', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    timeZone: BELGIUM_TIMEZONE,
  }).formatToParts(date);
  const year = Number(parts.find((p) => p.type === 'year')?.value ?? 0);
  const month = Number(parts.find((p) => p.type === 'month')?.value ?? 1);
  const day = Number(parts.find((p) => p.type === 'day')?.value ?? 1);
  return Math.floor(Date.UTC(year, month - 1, day) / MS_PER_DAY);
}
