import { describe, expect, it } from 'vitest';

import { getMapCityCenter } from '../data-access/map-city-centers';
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

const LIEGE = getMapCityCenter('Liège')!;
const NAMUR = getMapCityCenter('Namur')!;
const SERAING = getMapCityCenter('Seraing')!;

it('mesure la distance depuis le repère communal renvoyé pour un bien confidentiel', () => {
  const repere = { latitude: 50.71535, longitude: 5.54627 };
  const property = {
    localite: 'Slins',
    adresseConfidentielle: true,
    position: NAMUR,
    positionApproximative: repere,
  };

  expect(matchesSearchRadius(property, { center: repere, radiusKm: 5 })).toBe(true);
  expect(matchesSearchRadius(property, { center: NAMUR, radiusKm: 5 })).toBe(false);
  expect(resolveRadiusPosition({ ...property, localite: 'Namur', positionApproximative: null })).toBeNull();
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

    expect(matchesSearchRadius({ localite: 'Seraing', adresseConfidentielle: false, position: SERAING }, area)).toBe(true);
    expect(matchesSearchRadius({ localite: 'Namur', adresseConfidentielle: false, position: NAMUR }, area)).toBe(false);
  });

  it('utilise les coordonnées exactes d’un bien public, même sans centre de commune', () => {
    expect(resolveRadiusPosition({ localite: 'Localité inconnue', adresseConfidentielle: false, position: LIEGE }))
      .toBe(LIEGE);
  });

  it('ignore les coordonnées exactes confidentielles', () => {
    expect(resolveRadiusPosition({ localite: 'Namur', adresseConfidentielle: true, position: LIEGE }))
      .toMatchObject({ latitude: NAMUR.latitude, longitude: NAMUR.longitude });
  });

  it('utilise le centre de la commune si les coordonnées manquent ou sont invalides', () => {
    expect(resolveRadiusPosition({ localite: 'Liège', adresseConfidentielle: false, position: null }))
      .toMatchObject({ latitude: LIEGE.latitude, longitude: LIEGE.longitude });
    expect(resolveRadiusPosition({ localite: 'Liège', adresseConfidentielle: false, position: { latitude: 95, longitude: 5 } }))
      .toMatchObject({ latitude: LIEGE.latitude, longitude: LIEGE.longitude });
  });

  it('exclut un bien sans localisation publique exploitable', () => {
    expect(matchesSearchRadius({ localite: 'Localité inconnue', adresseConfidentielle: true, position: LIEGE }, createSearchArea(LIEGE, 25)!))
      .toBe(false);
  });
});
