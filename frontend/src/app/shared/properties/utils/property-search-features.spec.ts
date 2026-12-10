import { describe, expect, it } from 'vitest';

import type { PropertySearchResult } from '../models/property-search-result.model';

import { buildPropertySearchFeatures } from './property-search-features';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const PROPERTY: PropertySearchResult = {
  id: 1,

  title: 'Maison de test',

  price: 250000,

  city: 'Liège',

  postalCode: '4000',

  addressVisibility: 'city-only',

  imageUrl: '/test/property.png',

  transactionType: 'sale',

  isVisit360: false,

  bedrooms: 4,

  bathrooms: 2,

  areaM2: 185,
};

describe('Property search features', () => {
  // ==========================================
  // CARACTÉRISTIQUES PAR DÉFAUT
  // ==========================================

  it('affiche les caractéristiques habituelles sans filtre', () => {
    const features = buildPropertySearchFeatures(PROPERTY, {});

    expect(features.map((feature) => feature.id)).toEqual(['bedrooms', 'bathrooms', 'area']);

    expect(features.every((feature) => !feature.highlighted)).toBe(true);
  });

  // ==========================================
  // PRIORITÉ DES CRITÈRES
  // ==========================================

  it('priorise le jardin lorsqu’il est recherché', () => {
    const features = buildPropertySearchFeatures(
      PROPERTY,

      {
        jardin: true,
      },
    );

    expect(features.map((feature) => feature.id)).toEqual(['garden', 'bedrooms', 'bathrooms']);

    expect(features[0].highlighted).toBe(true);
  });

  it('priorise les chambres et les équipements recherchés', () => {
    const features = buildPropertySearchFeatures(
      PROPERTY,

      {
        nbChambresMin: 3,

        garage: true,

        jardin: true,
      },
    );

    expect(features.map((feature) => feature.id)).toEqual(['bedrooms', 'garage', 'garden']);

    expect(features.every((feature) => feature.highlighted)).toBe(true);
  });

  it('priorise la superficie recherchée', () => {
    const features = buildPropertySearchFeatures(
      PROPERTY,

      {
        surfaceMin: 150,
      },
    );

    expect(features[0].id).toBe('area');

    expect(features[0].highlighted).toBe(true);

    expect(features[0].params).toEqual({
      count: 185,
    });
  });

  // ==========================================
  // VALEURS RÉELLES DU BIEN
  // ==========================================

  it('affiche le nombre réel de chambres', () => {
    const features = buildPropertySearchFeatures(
      PROPERTY,

      {
        nbChambresMin: 3,
      },
    );

    expect(features[0].params).toEqual({
      count: 4,
    });
  });

  it('ne met pas en évidence une valeur incohérente', () => {
    const features = buildPropertySearchFeatures(
      PROPERTY,

      {
        nbChambresMin: 6,
      },
    );

    const bedrooms = features.find((feature) => feature.id === 'bedrooms');

    expect(bedrooms?.highlighted).toBe(false);
  });

  // ==========================================
  // LIMITATION DU NOMBRE DE CARACTÉRISTIQUES
  // ==========================================

  it('affiche trois caractéristiques au maximum', () => {
    const features = buildPropertySearchFeatures(
      PROPERTY,

      {
        garage: true,

        parking: true,

        jardin: true,

        terrasse: true,

        piscine: true,
      },
    );

    expect(features).toHaveLength(3);
  });

  it('ne duplique pas les caractéristiques', () => {
    const features = buildPropertySearchFeatures(
      PROPERTY,

      {
        nbChambresMin: 2,
      },
    );

    const ids = features.map((feature) => feature.id);

    expect(new Set(ids).size).toBe(ids.length);
  });

  // ==========================================
  // ABSENCE DE DONNÉES
  // ==========================================

  it('ignore les caractéristiques numériques indisponibles', () => {
    const features = buildPropertySearchFeatures(
      {
        ...PROPERTY,

        bedrooms: 0,

        bathrooms: 0,

        areaM2: 0,
      },

      {},
    );

    expect(features).toEqual([]);
  });

  it('ignore les valeurs numériques invalides', () => {
    const features = buildPropertySearchFeatures(
      {
        ...PROPERTY,

        bedrooms: Number.NaN,

        bathrooms: -1,

        areaM2: Infinity,
      },

      {},
    );

    expect(features).toEqual([]);
  });

  it('ignore les équipements non recherchés', () => {
    const features = buildPropertySearchFeatures(
      PROPERTY,

      {
        garage: false,

        jardin: null,
      },
    );

    expect(features.some((feature) => feature.id === 'garage' || feature.id === 'garden')).toBe(
      false,
    );
  });

  // ==========================================
  // RÉINITIALISATION DES FILTRES
  // ==========================================

  it('restaure les caractéristiques par défaut', () => {
    const filtered = buildPropertySearchFeatures(
      PROPERTY,

      {
        jardin: true,
      },
    );

    const reset = buildPropertySearchFeatures(
      PROPERTY,

      {},
    );

    expect(filtered[0].id).toBe('garden');

    expect(reset[0].id).toBe('bedrooms');
  });
});
