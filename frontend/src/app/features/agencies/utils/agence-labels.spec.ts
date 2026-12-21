import {
  hasAgenceSpecifications,
  parseSpecItems,
  resolveAgenceTagKey,
  resolveLanguageKey,
  resolvePropertyTypeKey,
  resolveServiceKey,
} from './agence-labels';

describe('agence-labels', () => {
  it('résout les codes stables de types de biens vers leurs clés de traduction', () => {
    expect(resolvePropertyTypeKey('APPARTEMENTS')).toBe('agences.detail.propertyTypeValues.APPARTEMENTS');
    expect(resolvePropertyTypeKey('MAISONS_DE_MAITRE')).toBe('agences.detail.propertyTypeValues.MAISONS_DE_MAITRE');
    expect(resolvePropertyTypeKey('PROJETS_NEUFS')).toBe('agences.detail.propertyTypeValues.PROJETS_NEUFS');
    expect(resolvePropertyTypeKey('Texte libre')).toBeNull();
  });

  it('résout les codes stables de services et transactions vers leurs clés de traduction', () => {
    expect(resolveServiceKey('VENTE')).toBe('agences.detail.serviceValues.VENTE');
    expect(resolveServiceKey('VISITES_VIRTUELLES')).toBe('agences.detail.serviceValues.VISITES_VIRTUELLES');
    expect(resolveServiceKey('ACCOMPAGNEMENT_NOTARIAL')).toBe('agences.detail.serviceValues.ACCOMPAGNEMENT_NOTARIAL');
    expect(resolveServiceKey('Vente résidentielle')).toBeNull();
  });

  it('résout les six codes de langue connus et renvoie null sinon', () => {
    expect(resolveLanguageKey('fr')).toBe('agences.detail.languages.fr');
    expect(resolveLanguageKey('ES')).toBe('agences.detail.languages.es');
    expect(resolveLanguageKey('it')).toBe('agences.detail.languages.it');
    expect(resolveLanguageKey('zz')).toBeNull();
  });

  it('résout les spécialités et tags connus sans dépendre des accents ni de la casse', () => {
    expect(resolveAgenceTagKey('Proximité des transports')).toBe('agences.detail.tagValues.PROXIMITE_TRANSPORTS');
    expect(resolveAgenceTagKey('Isolation renforcée')).toBe('agences.detail.tagValues.ISOLATION_RENFORCEE');
    expect(resolveAgenceTagKey('Espace extérieur')).toBe('agences.detail.tagValues.ESPACE_EXTERIEUR');
    expect(resolveAgenceTagKey('Vente')).toBe('agences.detail.serviceValues.VENTE');
    expect(resolveAgenceTagKey('Spécialité locale')).toBeNull();
  });

  it('découpe une liste de spécifications et garde le texte libre en repli', () => {
    expect(parseSpecItems('APPARTEMENTS, Villas de charme, ', resolvePropertyTypeKey)).toEqual([
      { key: 'agences.detail.propertyTypeValues.APPARTEMENTS', fallback: 'APPARTEMENTS' },
      { key: null, fallback: 'Villas de charme' },
    ]);
  });

  it('détecte si la section des spécifications contient au moins une information', () => {
    expect(
      hasAgenceSpecifications({ zone: ' ', propertyTypes: '', transactionPoles: '', languages: [] }),
    ).toBe(false);
    expect(
      hasAgenceSpecifications({ zone: 'Liège', propertyTypes: '', transactionPoles: '', languages: [] }),
    ).toBe(true);
    expect(
      hasAgenceSpecifications({ zone: '', propertyTypes: '', transactionPoles: '', languages: [{ code: 'fr' }] }),
    ).toBe(true);
  });
});
