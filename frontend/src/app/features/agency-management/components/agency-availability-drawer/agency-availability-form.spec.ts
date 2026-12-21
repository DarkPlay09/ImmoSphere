import { HttpErrorResponse } from '@angular/common/http';

import { AvailabilitySlot } from '../../../properties/data-access/property-availability.model';
import { AgencyListing } from '../../models/agency-listings.model';
import {
  classifyAgencySlot,
  computeSlotEndTime,
  isEligibleForAvailability,
  mapAvailabilityErrorKey,
} from './agency-availability-form';

const BASE_SLOT: AvailabilitySlot = {
  id: 1,
  date: '2026-12-22',
  heureDebut: '10:00:00',
  heureFin: '10:30:00',
  dureeMinutes: 30,
  etat: 'Libre',
  peutModifier: true,
  peutSupprimer: true,
  rendezVousId: null,
  nomClient: null,
  telephoneClient: null,
};

const BASE_LISTING: AgencyListing = {
  id: 10,
  title: 'Maison test',
  imageUrl: null,
  street: null,
  postalCode: '4000',
  city: 'Liège',
  price: 250000,
  livingArea: 120,
  transactionType: 'Vente',
  publicationStatus: 'Publiee',
  commercialStatus: 'Disponible',
  archived: false,
  lastModifiedUtc: null,
  agent: { id: 1, firstName: 'Claire', lastName: 'Renard', photoUrl: null },
  isOwnListing: true,
};

describe('agency-availability-form', () => {
  it('calcule l’heure de fin à partir de l’heure de début et de la durée', () => {
    expect(computeSlotEndTime('10:00', 30)).toBe('10:30');
    expect(computeSlotEndTime('14:45', 45)).toBe('15:30');
    expect(computeSlotEndTime('10:00', 10)).toBeNull();
    expect(computeSlotEndTime('10:00', 180)).toBeNull();
    expect(computeSlotEndTime('23:30', 60)).toBeNull();
    expect(computeSlotEndTime('invalid', 30)).toBeNull();
  });

  it('classe les créneaux en libre, pris et passé', () => {
    expect(classifyAgencySlot(BASE_SLOT, '2026-12-20', '10:00')).toBe('free');
    expect(classifyAgencySlot({ ...BASE_SLOT, etat: 'Confirme' }, '2026-12-20', '10:00')).toBe('booked');
    expect(classifyAgencySlot({ ...BASE_SLOT, date: '2026-12-19' }, '2026-12-20', '10:00')).toBe('past');
    expect(classifyAgencySlot({ ...BASE_SLOT, date: '2026-12-20', heureDebut: '09:30:00' }, '2026-12-20', '10:00')).toBe('past');
  });

  it('filtre les annonces éligibles aux disponibilités (uniquement propres annonces non vendues)', () => {
    expect(isEligibleForAvailability(BASE_LISTING)).toBe(true);
    expect(isEligibleForAvailability({ ...BASE_LISTING, isOwnListing: false })).toBe(false);
    expect(isEligibleForAvailability({ ...BASE_LISTING, commercialStatus: 'Vendu' })).toBe(false);
    expect(isEligibleForAvailability({ ...BASE_LISTING, archived: true })).toBe(false);
  });

  it('traduit les codes d’erreur de disponibilité en clés i18n', () => {
    expect(mapAvailabilityErrorKey(new HttpErrorResponse({ status: 409, error: { code: 'slot_overlap' } }))).toBe(
      'agencyManagement.appointments.availability.errors.overlap',
    );
    expect(mapAvailabilityErrorKey(new HttpErrorResponse({ status: 400, error: { code: 'slot_in_past' } }))).toBe(
      'agencyManagement.appointments.availability.errors.inPast',
    );
    expect(mapAvailabilityErrorKey(new HttpErrorResponse({ status: 403, error: { code: 'access_denied' } }))).toBe(
      'agencyManagement.appointments.availability.errors.forbidden',
    );
  });
});
