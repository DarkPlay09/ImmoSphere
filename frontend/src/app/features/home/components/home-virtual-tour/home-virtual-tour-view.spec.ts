import { describe, expect, it, vi } from 'vitest';

import { firstValueFrom, of, throwError } from 'rxjs';

import type { HomeProperty } from '../../data-access/home-property.model';

import type { BienDetailResponseDto } from '../../../properties/data-access/property-detail-response.model';

import { loadFeaturedVirtualTour, virtualTourCandidates } from './home-virtual-tour-view';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const CANDIDATE: Pick<HomeProperty, 'id' | 'isVisit360' | 'commercialStatus'> = {
  id: 1,

  isVisit360: true,

  commercialStatus: 'Disponible',
};

const DETAIL: Pick<BienDetailResponseDto, 'id' | 'vues360' | 'etatCommercial' | 'typeTransaction'> =
  {
    id: 1,

    typeTransaction: 'Vente',

    etatCommercial: 'Disponible',

    vues360: [
      {
        url: '/test/panorama.jpg',

        libelle: 'Séjour',

        ordre: 0,

        texteAlternatif: 'Panorama de test',
      },
    ],
  };

describe('Home virtual tour view', () => {
  // ==========================================
  // SÉLECTION DES BIENS
  // ==========================================

  it('conserve les biens possédant une visite virtuelle', () => {
    expect(virtualTourCandidates([CANDIDATE])).toEqual([CANDIDATE]);
  });

  it('exclut les biens sans visite virtuelle', () => {
    expect(
      virtualTourCandidates([
        {
          ...CANDIDATE,

          isVisit360: false,
        },
      ]),
    ).toEqual([]);
  });

  it.each(['Vendu', 'Loué'] as const)(
    'exclut les biens dont le statut est %s',
    (commercialStatus) => {
      expect(
        virtualTourCandidates([
          {
            ...CANDIDATE,

            commercialStatus,
          },
        ]),
      ).toEqual([]);
    },
  );

  // ==========================================
  // CHARGEMENT DU BIEN
  // ==========================================

  it('charge le premier bien valide', async () => {
    const getById = vi.fn(() => of(DETAIL));

    const property = await firstValueFrom(
      loadFeaturedVirtualTour(
        [
          CANDIDATE,
          {
            ...CANDIDATE,

            id: 2,
          },
        ],

        getById,
      ),
    );

    expect(property).toEqual(DETAIL);

    expect(getById).toHaveBeenCalledTimes(1);

    expect(getById).toHaveBeenCalledWith(1);
  });

  it('essaie le bien suivant si les panoramas sont absents', async () => {
    const getById = vi.fn((id: number) =>
      of({
        ...DETAIL,

        id,

        vues360: id === 1 ? [] : DETAIL.vues360,
      }),
    );

    const property = await firstValueFrom(
      loadFeaturedVirtualTour(
        [
          CANDIDATE,
          {
            ...CANDIDATE,

            id: 2,
          },
        ],

        getById,
      ),
    );

    expect(property?.id).toBe(2);

    expect(getById).toHaveBeenCalledTimes(2);
  });

  it('ignore un bien devenu indisponible', async () => {
    const property = await firstValueFrom(
      loadFeaturedVirtualTour(
        [CANDIDATE],

        () =>
          of({
            ...DETAIL,

            etatCommercial: 'Vendu' as const,
          }),
      ),
    );

    expect(property).toBeNull();
  });

  it('ignore une réponse correspondant à un autre bien', async () => {
    const property = await firstValueFrom(
      loadFeaturedVirtualTour(
        [CANDIDATE],

        () =>
          of({
            ...DETAIL,

            id: 99,
          }),
      ),
    );

    expect(property).toBeNull();
  });

  it('accepte les biens proposés à la location', async () => {
    const property = await firstValueFrom(
      loadFeaturedVirtualTour(
        [CANDIDATE],

        () =>
          of({
            ...DETAIL,

            typeTransaction: 'Location',
          }),
      ),
    );

    expect(property?.typeTransaction).toBe('Location');
  });

  it('ignore les types de transaction inconnus', async () => {
    const property = await firstValueFrom(
      loadFeaturedVirtualTour(
        [CANDIDATE],

        () =>
          of({
            ...DETAIL,

            typeTransaction: 'Inconnu',
          }),
      ),
    );

    expect(property).toBeNull();
  });

  // ==========================================
  // ABSENCE DE DONNÉES
  // ==========================================

  it('ne lance aucune requête sans candidat', async () => {
    const getById = vi.fn(() => of(DETAIL));

    const property = await firstValueFrom(loadFeaturedVirtualTour([], getById));

    expect(property).toBeNull();

    expect(getById).not.toHaveBeenCalled();
  });

  // ==========================================
  // GESTION DES ERREURS
  // ==========================================

  it('essaie le candidat suivant après une erreur', async () => {
    const getById = vi.fn((id: number) =>
      id === 1
        ? throwError(() => new Error('Test error'))
        : of({
            ...DETAIL,

            id,
          }),
    );

    const property = await firstValueFrom(
      loadFeaturedVirtualTour(
        [
          CANDIDATE,
          {
            ...CANDIDATE,

            id: 2,
          },
        ],

        getById,
      ),
    );

    expect(property?.id).toBe(2);
  });

  it('signale une erreur si aucun bien ne peut être chargé', async () => {
    await expect(
      firstValueFrom(
        loadFeaturedVirtualTour(
          [CANDIDATE],

          () => throwError(() => new Error('Test error')),
        ),
      ),
    ).rejects.toThrow();
  });
});
