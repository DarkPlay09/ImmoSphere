import { describe, expect, it } from 'vitest';

import { mapPropertyAdvertiser } from './property-advertiser.mapper';

describe('Property advertiser mapper', () => {
  // ==========================================
  // VENDEUR PARTICULIER
  // ==========================================

  it('identifie un vendeur particulier', () => {
    expect(
      mapPropertyAdvertiser({
        nom: 'Vendeur Test',

        agenceId: null,

        nomAgence: null,
      }),
    ).toEqual({
      kind: 'private',

      name: 'Vendeur Test',

      agencyId: null,
    });
  });

  // ==========================================
  // AGENCE IMMOBILIÈRE
  // ==========================================

  it('identifie une agence immobilière', () => {
    expect(
      mapPropertyAdvertiser({
        nom: 'Agent Test',

        agenceId: 12,

        nomAgence: 'Agence Test',
      }),
    ).toEqual({
      kind: 'agency',

      name: 'Agence Test',

      agencyId: 12,
    });
  });

  it('identifie une agence sans nom renseigné', () => {
    expect(
      mapPropertyAdvertiser({
        nom: 'Agent Test',

        agenceId: 12,

        nomAgence: null,
      }),
    ).toEqual({
      kind: 'agency',

      name: null,

      agencyId: 12,
    });
  });

  // ==========================================
  // DONNÉES INDISPONIBLES
  // ==========================================

  it.each([null, undefined, {}])('ne suppose pas un type de vendeur sans données', (seller) => {
    expect(mapPropertyAdvertiser(seller)).toBeNull();
  });

  it('ne considère pas un identifiant invalide comme un particulier', () => {
    expect(
      mapPropertyAdvertiser({
        nom: 'Agent Test',

        agenceId: -1,

        nomAgence: null,
      }),
    ).toBeNull();
  });

  it('refuse une affiliation incohérente', () => {
    expect(
      mapPropertyAdvertiser({
        nom: 'Agent Test',

        agenceId: null,

        nomAgence: 'Agence Test',
      }),
    ).toBeNull();
  });

  // ==========================================
  // NORMALISATION
  // ==========================================

  it('supprime les espaces inutiles du nom', () => {
    const advertiser = mapPropertyAdvertiser({
      nom: '  Vendeur Test  ',

      agenceId: null,

      nomAgence: null,
    });

    expect(advertiser?.name).toBe('Vendeur Test');
  });

  it('ne crée pas de nom fictif', () => {
    const advertiser = mapPropertyAdvertiser({
      nom: '   ',

      agenceId: null,

      nomAgence: null,
    });

    expect(advertiser?.name).toBeNull();
  });
});
