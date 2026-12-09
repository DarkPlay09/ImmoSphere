import { describe, expect, it, vi } from 'vitest';

import { firstValueFrom, of, throwError } from 'rxjs';

import type {
  PropertySearchApiItem,
  PropertySearchApiResponse,
  PropertySearchQuery,
} from '../models/property-search-api.model';

import { readProvinceIds, searchByProvinces } from './property-province-search';

// ==========================================
// DONNÉES EXCLUSIVEMENT RÉSERVÉES AUX TESTS
// ==========================================

const PROVINCES = [
  { id: 1, libelle: 'Liège' },
  { id: 2, libelle: 'Namur' },
  { id: 3, libelle: 'Hainaut' },
];

function createProperty(
  id: number,

  province: string | null,
): PropertySearchApiItem {
  return {
    id,

    titre: `Bien de test ${id}`,

    description: null,

    prix: 250000,

    codePostal: '4000',

    localite: 'Localité de test',

    province,

    adresseConfidentielle: false,

    typeBien: 'Maison',

    typeTransaction: 'Vente',

    peb: 'B',

    surfaceHabitable: 120,

    nombreChambres: 3,

    nombreSallesDeBain: 1,

    imagePrincipale: null,

    nombrePhotos: 0,
  };
}

function createResponse(
  properties: PropertySearchApiItem[],

  page = 1,

  total = properties.length,

  totalPages = 1,
): PropertySearchApiResponse {
  return {
    biens: properties,

    total,

    page,

    taillePage: 50,

    nombrePages: totalPages,
  };
}

describe('Property province search', () => {
  // ==========================================
  // LECTURE DES IDENTIFIANTS
  // ==========================================

  it('lit plusieurs identifiants', () => {
    expect(readProvinceIds(['1', '2', '3'])).toEqual([1, 2, 3]);
  });

  it('supprime les doublons', () => {
    expect(readProvinceIds(['1', '2', '1'])).toEqual([1, 2]);
  });

  it('ignore les identifiants invalides', () => {
    expect(readProvinceIds(['0', '-1', 'abc', '1.5', '', '2'])).toEqual([2]);
  });

  // ==========================================
  // RECHERCHE CLASSIQUE
  // ==========================================

  it('conserve une seule requête sans province', async () => {
    const response = createResponse([]);

    const search = vi.fn(() => of(response));

    const result = await firstValueFrom(
      searchByProvinces(
        { page: 1 },

        [],

        PROVINCES,

        search,
      ),
    );

    expect(result).toEqual(response);

    expect(search).toHaveBeenCalledTimes(1);

    expect(search).toHaveBeenCalledWith({
      page: 1,
    });
  });

  it('utilise le filtre natif pour une seule province', async () => {
    const search = vi.fn(() => of(createResponse([])));

    await firstValueFrom(
      searchByProvinces(
        { page: 1 },

        [2],

        PROVINCES,

        search,
      ),
    );

    expect(search).toHaveBeenCalledTimes(1);

    expect(search).toHaveBeenCalledWith({
      page: 1,

      provinceId: 2,
    });
  });

  // ==========================================
  // RECHERCHE MULTIPLE
  // ==========================================

  it('conserve uniquement les provinces sélectionnées', async () => {
    const search = vi.fn(() =>
      of(
        createResponse([
          createProperty(1, 'Liège'),

          createProperty(2, 'Hainaut'),

          createProperty(3, 'Namur'),
        ]),
      ),
    );

    const result = await firstValueFrom(
      searchByProvinces(
        {},

        [1, 2],

        PROVINCES,

        search,
      ),
    );

    expect(result.biens.map((property) => property.id)).toEqual([1, 3]);

    expect(result.total).toBe(2);
  });

  it('préserve l’ordre fourni par le serveur', async () => {
    const search = vi.fn(() =>
      of(
        createResponse([
          createProperty(3, 'Namur'),

          createProperty(9, 'Liège'),

          createProperty(2, 'Namur'),
        ]),
      ),
    );

    const result = await firstValueFrom(
      searchByProvinces(
        { tri: 'id-desc' },

        [1, 2],

        PROVINCES,

        search,
      ),
    );

    expect(result.biens.map((property) => property.id)).toEqual([3, 9, 2]);
  });

  // ==========================================
  // PAGINATION
  // ==========================================

  it('reconstruit la pagination sur plusieurs pages API', async () => {
    const search = vi.fn((query: PropertySearchQuery) =>
      of(
        query.page === 1
          ? createResponse(
              [
                createProperty(1, 'Liège'),

                createProperty(2, 'Hainaut'),

                createProperty(3, 'Namur'),
              ],

              1,

              5,

              2,
            )
          : createResponse(
              [createProperty(4, 'Liège'), createProperty(5, 'Namur')],

              2,

              5,

              2,
            ),
      ),
    );

    const result = await firstValueFrom(
      searchByProvinces(
        {
          page: 2,

          taillePage: 2,
        },

        [1, 2],

        PROVINCES,

        search,
      ),
    );

    expect(result.biens.map((property) => property.id)).toEqual([4, 5]);

    expect(result.total).toBe(4);

    expect(result.nombrePages).toBe(2);

    expect(result.page).toBe(2);

    expect(search).toHaveBeenCalledTimes(2);
  });

  // ==========================================
  // CONSERVATION DES CRITÈRES
  // ==========================================

  it('conserve les autres filtres et le tri', async () => {
    const search = vi.fn(() => of(createResponse([])));

    await firstValueFrom(
      searchByProvinces(
        {
          jardin: true,

          prixMax: 350000,

          tri: 'prix-asc',
        },

        [1, 2],

        PROVINCES,

        search,
      ),
    );

    expect(search).toHaveBeenCalledWith({
      jardin: true,

      prixMax: 350000,

      tri: 'prix-asc',

      page: 1,

      taillePage: 50,
    });
  });

  // ==========================================
  // DONNÉES INDISPONIBLES
  // ==========================================

  it('exclut les biens dont la province est inconnue', async () => {
    const search = () => of(createResponse([createProperty(1, null)]));

    const result = await firstValueFrom(
      searchByProvinces(
        {},

        [1, 2],

        PROVINCES,

        search,
      ),
    );

    expect(result.total).toBe(0);

    expect(result.biens).toEqual([]);
  });

  it('refuse une province absente des options', async () => {
    const search = vi.fn(() => of(createResponse([])));

    await expect(
      firstValueFrom(
        searchByProvinces(
          {},

          [99],

          PROVINCES,

          search,
        ),
      ),
    ).rejects.toThrow();

    expect(search).not.toHaveBeenCalled();
  });

  // ==========================================
  // GESTION DES ERREURS
  // ==========================================

  it('ne retourne pas de résultats partiels en cas d’erreur', async () => {
    const search = vi.fn((query: PropertySearchQuery) =>
      query.page === 1
        ? of(
            createResponse(
              [createProperty(1, 'Liège')],

              1,

              2,

              2,
            ),
          )
        : throwError(() => new Error('Erreur API')),
    );

    await expect(
      firstValueFrom(
        searchByProvinces(
          {},

          [1, 2],

          PROVINCES,

          search,
        ),
      ),
    ).rejects.toThrow('Erreur API');
  });
  // ==========================================
  // FILTRAGE SUPPLÉMENTAIRE ET PAGINATION
  // ==========================================

  it('combine plusieurs provinces avec un filtre supplémentaire', async () => {
    const search = vi.fn(() => of(createResponse([
      createProperty(1, 'Liège'),
      createProperty(2, 'Hainaut'),
      createProperty(3, 'Namur'),
    ])));

    const result = await firstValueFrom(searchByProvinces({}, [1, 2], PROVINCES, search,
      (property) => property.id !== 3,
    ));

    expect(result.biens.map((property) => property.id)).toEqual([1]);
    expect(result.total).toBe(1);
  });

  it('filtre toutes les pages avant de reconstruire la pagination, sans province', async () => {
    const search = vi.fn((query: PropertySearchQuery) => of(query.page === 1
      ? createResponse([createProperty(1, 'Liège'), createProperty(2, 'Namur')], 1, 4, 2)
      : createResponse([createProperty(3, 'Liège'), createProperty(4, 'Namur')], 2, 4, 2),
    ));

    const result = await firstValueFrom(searchByProvinces({ page: 2, taillePage: 1 }, [], PROVINCES, search,
      (property) => property.id % 2 === 1,
    ));

    expect(result.total).toBe(2);
    expect(result.nombrePages).toBe(2);
    expect(result.biens.map((property) => property.id)).toEqual([3]);
    expect(search).toHaveBeenCalledTimes(2);
  });

  it('conserve le filtre natif pour une seule province avec un filtre supplémentaire', async () => {
    const search = vi.fn(() => of(createResponse([createProperty(1, 'Liège')])));

    await firstValueFrom(searchByProvinces({}, [1], PROVINCES, search, () => true));

    expect(search).toHaveBeenCalledWith(expect.objectContaining({ provinceId: 1, page: 1, taillePage: 50 }));
  });
});
