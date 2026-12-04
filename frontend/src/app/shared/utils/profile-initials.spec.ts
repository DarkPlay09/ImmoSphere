import { getMonogram, getProfileInitials } from './profile-initials';

describe('profile-initials', () => {
  // UC26 : le monogramme d'une agence ignore la ponctuation (« (démo) » ne donne plus « ( »).
  it('prend les deux premiers mots qui contiennent des lettres pour le monogramme', () => {
    expect(getMonogram('Immo Meuse (démo)')).toBe('IM');
    expect(getMonogram('« Horizon » — Immo Liège')).toBe('HI');
  });

  it('ignore les mots sans lettre pour les initiales d’une personne', () => {
    expect(getProfileInitials('Noah Lambert (démo)')).toBe('ND');
    expect(getProfileInitials('Émilie - Dubois')).toBe('ÉD');
  });

  it('renvoie « ? » quand le nom ne contient aucune lettre', () => {
    expect(getMonogram(' (…) ')).toBe('?');
    expect(getProfileInitials('')).toBe('?');
  });
});
