import { describe, expect, it } from 'vitest';

import type { Property } from '../models/property.model';

import { mapPropertyToMarker, publicMapPosition } from './property-map.mapper';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const PROPERTY: Property = {
  id: 1,

  title: 'Maison de test',

  price: 250000,

  city: 'Namur',

  postalCode: '5000',

  addressVisibility: 'full',

  imageUrl: '/test/property.png',

  transactionType: 'sale',

  isVisit360: false,

  bedrooms: 3,

  bathrooms: 1,

  areaM2: 120,
};

const POSITION = {
  latitude: 50.475,

  longitude: 4.875,
};

describe('Property map mapper', () => {
  // ==========================================
  // ADRESSES PUBLIQUES
  // ==========================================

  it('utilise les coordonnées exactes publiques', () => {
    const marker = mapPropertyToMarker(
      PROPERTY,

      {
        addressConfidential: false,

        position: POSITION,
      },
    );

    expect(marker).toMatchObject({
      ...POSITION,

      locationPrecision: 'exact',
    });
  });

  it.each([undefined, 'Province inconnue'])('utilise la région de l’API sans province reconnue (%s)', (province) => {
    expect(mapPropertyToMarker({ ...PROPERTY, city: 'Tervuren' }, {
      province,
      region: 'flanders',
      addressConfidential: false,
      position: POSITION,
    })?.region).toBe('flanders');
  });

  it('conserve les biens publics hors du référentiel des communes', () => {
    const marker = mapPropertyToMarker(
      {
        ...PROPERTY,

        city: 'Commune absente du référentiel',
      },

      {
        province: 'Namur',
        region: 'flanders',

        addressConfidential: false,

        position: POSITION,
      },
    );

    expect(marker).toMatchObject({
      ...POSITION,

      region: 'wallonia',

      locationPrecision: 'exact',
    });
  });

  // ==========================================
  // CONFIDENTIALITÉ
  // ==========================================

  it('ignore les coordonnées confidentielles', () => {
    expect(publicMapPosition(true, POSITION)).toBeNull();
  });

  it('ignore les coordonnées si la confidentialité est inconnue', () => {
    expect(publicMapPosition(undefined, POSITION)).toBeNull();
  });

  it('affiche le repère communal de l’API pour Slins', () => {
    const positionApproximative = { latitude: 50.71535, longitude: 5.54627 };
    const marker = mapPropertyToMarker({ ...PROPERTY, city: 'Slins' }, {
      addressConfidential: true,
      position: POSITION,
      positionApproximative,
    });

    expect(marker).toMatchObject({ ...positionApproximative, locationPrecision: 'confidential' });
  });

  it('ne substitue pas un centre local si l’API indique que le repère est indisponible', () => {
    expect(mapPropertyToMarker(PROPERTY, {
      addressConfidential: true,
      positionApproximative: null,
    })).toBeNull();
  });

  it('masque le marqueur confidentiel si l’API omet le repère communal', () => {
    const marker = mapPropertyToMarker(
      PROPERTY,

      {
        addressConfidential: true,

        position: POSITION,
      },
    );

    expect(marker).toBeNull();
  });

  // ==========================================
  // COORDONNÉES ABSENTES
  // ==========================================

  it('indique une position approximative sans coordonnées exactes', () => {
    const marker = mapPropertyToMarker(
      PROPERTY,

      {
        addressConfidential: false,

        position: null,
        positionApproximative: POSITION,
      },
    );

    expect(marker?.locationPrecision).toBe('approximate');
  });

  it('ne crée pas de marqueur sans localisation exploitable', () => {
    const marker = mapPropertyToMarker(
      {
        ...PROPERTY,

        city: 'Commune inconnue',
      },

      {
        addressConfidential: true,

        position: POSITION,
      },
    );

    expect(marker).toBeNull();
  });

  // ==========================================
  // COORDONNÉES INVALIDES
  // ==========================================

  it.each([
    { latitude: 100, longitude: 4.5 },
    { latitude: 50.5, longitude: 200 },
    { latitude: Number.NaN, longitude: 4.5 },
    { latitude: 50.5, longitude: Infinity },
    { latitude: 0, longitude: 0 },
  ])('refuse les coordonnées invalides : %j', (position) => {
    expect(publicMapPosition(false, position)).toBeNull();
  });
});
