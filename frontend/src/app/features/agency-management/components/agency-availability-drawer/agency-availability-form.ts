import { HttpErrorResponse } from '@angular/common/http';

import {
  AvailabilitySlot,
  addCalendarDays,
  getTodayKey,
} from '../../../properties/data-access/property-availability.model';
import { AgencyListing } from '../../models/agency-listings.model';

/** Bornes alignées sur ReglesGestionDisponibilites (backend). */
export const MIN_SLOT_DURATION_MINUTES = 15;
export const MAX_SLOT_DURATION_MINUTES = 120;
export const DEFAULT_SLOT_DURATION_MINUTES = 30;
export const SLOT_DURATION_OPTIONS = [15, 30, 45, 60, 90, 120] as const;

/** Fenêtre de 42 jours (limite API) incluant créneaux passés et à venir. */
export const AVAILABILITY_PAST_DAYS = 14;
export const AVAILABILITY_FUTURE_DAYS = 27;

export type AgencySlotCategory = 'free' | 'booked' | 'past';

const TIME_PATTERN = /^([01]\d|2[0-3]):([0-5]\d)$/;
const MINUTES_PER_DAY = 24 * 60;

/** Calcule l'heure de fin HH:mm à partir d'une heure de début et d'une durée ; `null` si invalide ou dépasse minuit. */
export function computeSlotEndTime(startTime: string, durationMinutes: number): string | null {
  const match = TIME_PATTERN.exec(startTime.trim());
  if (!match) {
    return null;
  }
  if (
    !Number.isInteger(durationMinutes) ||
    durationMinutes < MIN_SLOT_DURATION_MINUTES ||
    durationMinutes > MAX_SLOT_DURATION_MINUTES
  ) {
    return null;
  }

  const startMinutes = Number(match[1]) * 60 + Number(match[2]);
  const endMinutes = startMinutes + durationMinutes;
  if (endMinutes >= MINUTES_PER_DAY) {
    return null;
  }

  const hours = String(Math.floor(endMinutes / 60)).padStart(2, '0');
  const minutes = String(endMinutes % 60).padStart(2, '0');
  return `${hours}:${minutes}`;
}

/** Retourne la plage [dateDebut, dateFin] de 42 jours centrée autour d'aujourd'hui (passés + à venir). */
export function buildAvailabilityWindow(todayKey = getTodayKey()): { dateDebut: string; dateFin: string } {
  return {
    dateDebut: addCalendarDays(todayKey, -AVAILABILITY_PAST_DAYS),
    dateFin: addCalendarDays(todayKey, AVAILABILITY_FUTURE_DAYS),
  };
}

/** Annonce de l'agent connecté éligible à la prise de rendez-vous. */
export function isEligibleForAvailability(listing: AgencyListing): boolean {
  return (
    listing.isOwnListing &&
    !listing.archived &&
    listing.publicationStatus !== 'RetireeParModeration' &&
    listing.commercialStatus !== 'Vendu' &&
    listing.commercialStatus !== 'Loué'
  );
}

/** Classe un créneau en libre, pris ou passé pour l'affichage dans l'espace agent. */
export function classifyAgencySlot(slot: AvailabilitySlot, todayKey = getTodayKey(), nowTimeHm?: string): AgencySlotCategory {
  if (isSlotInPast(slot, todayKey, nowTimeHm)) {
    return 'past';
  }
  return slot.etat === 'Libre' ? 'free' : 'booked';
}

export function isSlotInPast(slot: AvailabilitySlot, todayKey = getTodayKey(), nowTimeHm?: string): boolean {
  if (slot.date < todayKey) {
    return true;
  }
  if (slot.date > todayKey) {
    return false;
  }
  const currentHm = nowTimeHm ?? currentBrusselsHm();
  return slot.heureDebut.slice(0, 5) <= currentHm;
}

export function currentBrusselsHm(now = new Date()): string {
  return new Intl.DateTimeFormat('en-GB', {
    timeZone: 'Europe/Brussels',
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).format(now);
}

/** Traduit le code d'erreur stable de GestionDisponibilitesController en clé i18n. */
export function mapAvailabilityErrorKey(error: unknown): string {
  const code =
    error instanceof HttpErrorResponse
      ? ((error.error as { code?: unknown } | null)?.code ?? null)
      : null;

  switch (code) {
    case 'slot_overlap':
      return 'agencyManagement.appointments.availability.errors.overlap';
    case 'slot_in_past':
      return 'agencyManagement.appointments.availability.errors.inPast';
    case 'invalid_duration':
      return 'agencyManagement.appointments.availability.errors.invalidDuration';
    case 'invalid_time_range':
    case 'invalid_local_time':
      return 'agencyManagement.appointments.availability.errors.invalidTime';
    case 'property_unavailable':
    case 'listing_not_eligible':
      return 'agencyManagement.appointments.availability.errors.propertyUnavailable';
    case 'slot_not_available':
      return 'agencyManagement.appointments.availability.errors.slotBooked';
    case 'access_denied':
      return 'agencyManagement.appointments.availability.errors.forbidden';
    default:
      return 'agencyManagement.appointments.availability.errors.generic';
  }
}
