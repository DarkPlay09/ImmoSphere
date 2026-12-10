import { describe, expect, it } from 'vitest';

import {
  createSearchArea,
  distanceInKilometers,
  matchesSearchRadius,
  readSearchLocation,
  readSearchRadius,
  resolveRadiusPosition,
} from './property-radius-search';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const LIEGE = { latitude: 50.63178, longitude: 5.59047 };
const NAMUR = { latitude: 50.47, longitude: 4.87 };
const SERAING = { latitude: 50.60, longitude: 5.51 };

it('mesure la distance depuis le repère communal renvoyé pour un bien confidentiel', () => {
  const repere = { latitude: 50.71535, longitude: 5.54627 };
  const property = {
    adresseConfidentielle: true,
    position: NAMUR,
    positionApproximative: repere,
  };

  expect(matchesSearchRadius(property, { center: repere, radiusKm: 5 })).toBe(true);
  expect(matchesSearchRadius(property, { center: NAMUR, radiusKm: 5 })).toBe(false);
  expect(resolveRadiusPosition({ ...property, positionApproximative: null })).toBeNull();
});

describe('Property radius search', () => {
  it.each([5, 10, 15, 20, 25, 50, 100])('accepte un rayon de %s km', (radius) => {
    expect(readSearchRadius(String(radius))).toBe(radius);
  });

  it.each([null, '', '0', '-10', 'abc', '12', '200'])('ignore un rayon invalide : %s', (radius) => {
    expect(readSearchRadius(radius)).toBeNull();
  });

  it('sépare le nom de commune et le code postal entre parenthèses', () => {
    expect(readSearchLocation(' Liège (4000) ')).toEqual({ localite: 'Liège', codePostal: '4000' });
    expect(readSearchLocation('Tervuren')).toEqual({ localite: 'Tervuren' });
    expect(readSearchLocation('4000')).toEqual({ codePostal: '4000' });
  });

  it('refuse un repère manquant ou invalide', () => {
    expect(createSearchArea(null, 25)).toBeNull();
    expect(createSearchArea({ latitude: 91, longitude: 5 }, 25)).toBeNull();
  });

  it('retourne zéro pour deux positions identiques', () => {
    expect(distanceInKilometers(LIEGE, LIEGE)).toBeCloseTo(0);
  });

  it('calcule une distance symétrique', () => {
    expect(distanceInKilometers(LIEGE, NAMUR)).toBeCloseTo(distanceInKilometers(NAMUR, LIEGE));
  });

  it('calcule un degré de longitude à l’équateur', () => {
    expect(distanceInKilometers({ latitude: 0, longitude: 0 }, { latitude: 0, longitude: 1 }))
      .toBeCloseTo(111.195, 2);
  });

  it('inclut les biens dans le rayon et exclut ceux hors du rayon', () => {
    const area = createSearchArea(LIEGE, 25)!;

    expect(matchesSearchRadius({ adresseConfidentielle: false, position: SERAING }, area)).toBe(true);
    expect(matchesSearchRadius({ adresseConfidentielle: false, position: NAMUR }, area)).toBe(false);
  });

  it('utilise les coordonnées exactes d’un bien public, même sans centre de commune', () => {
    expect(resolveRadiusPosition({ adresseConfidentielle: false, position: LIEGE }))
      .toBe(LIEGE);
  });

  it('ignore les coordonnées exactes confidentielles', () => {
    expect(resolveRadiusPosition({ adresseConfidentielle: true, position: LIEGE, positionApproximative: NAMUR }))
      .toMatchObject({ latitude: NAMUR.latitude, longitude: NAMUR.longitude });
  });

  it('utilise le repère communal de l’API si les coordonnées manquent ou sont invalides', () => {
    expect(resolveRadiusPosition({ adresseConfidentielle: false, position: null, positionApproximative: LIEGE }))
      .toMatchObject({ latitude: LIEGE.latitude, longitude: LIEGE.longitude });
    expect(resolveRadiusPosition({
      adresseConfidentielle: false,
      position: { latitude: 95, longitude: 5 },
      positionApproximative: LIEGE,
    }))
      .toMatchObject({ latitude: LIEGE.latitude, longitude: LIEGE.longitude });
  });

  it('exclut un bien sans localisation publique exploitable', () => {
    expect(matchesSearchRadius({ adresseConfidentielle: true, position: LIEGE }, createSearchArea(LIEGE, 25)!))
      .toBe(false);
  });
});
