import type { AuthenticatedUser } from '../../../features/auth/data-access/auth-session.service';
import { resolveUserMenuLinks } from './user-menu-navigation';

function makeUser(overrides: Partial<AuthenticatedUser>): AuthenticatedUser {
  return {
    id: 'user-1',
    email: 'user@example.test',
    givenName: 'Alex',
    name: 'Demo',
    role: 'Client',
    isVerified: false,
    hasAgency: false,
    ...overrides,
  };
}

describe('resolveUserMenuLinks', () => {
  it('retourne une liste vide sans utilisateur', () => {
    expect(resolveUserMenuLinks(null, '/')).toEqual([]);
  });

  it('propose profil et espace personnel pour un client sans espace professionnel', () => {
    const links = resolveUserMenuLinks(makeUser({ role: 'Client' }), '/account/appointments');

    expect(links.map((item) => [item.id, item.route, item.isCurrent, item.ariaCurrent])).toEqual([
      ['profile', '/account/profile', false, null],
      ['personal', '/account', true, 'true'],
    ]);
  });

  it('propose l’espace admin et le profil admin pour un administrateur', () => {
    const links = resolveUserMenuLinks(makeUser({ role: 'Administrateur' }), '/admin/listings');

    expect(links.map((item) => [item.id, item.route, item.isCurrent, item.ariaCurrent])).toEqual([
      ['profile', '/admin/profile', false, null],
      ['personal', '/account', false, null],
      ['professional', '/admin', true, 'true'],
    ]);
  });

  it('marque uniquement le profil comme courant sur /admin/profile', () => {
    const links = resolveUserMenuLinks(makeUser({ role: 'Administrateur' }), '/admin/profile');

    expect(links.find((item) => item.id === 'profile')?.ariaCurrent).toBe('page');
    expect(links.find((item) => item.id === 'professional')?.isCurrent).toBe(false);
  });

  it('propose l’espace agence pour un agent rattaché à une agence et le masque sans agence', () => {
    const withAgency = resolveUserMenuLinks(
      makeUser({ role: 'Agent immobilier', hasAgency: true }),
      '/agency/properties',
    );
    expect(withAgency.map((item) => [item.id, item.route, item.isCurrent])).toEqual([
      ['profile', '/agency/profile', false],
      ['personal', '/account', false],
      ['professional', '/agency', true],
    ]);

    const withoutAgency = resolveUserMenuLinks(
      makeUser({ role: 'Agent immobilier', hasAgency: false }),
      '/',
    );
    expect(withoutAgency.map((item) => [item.id, item.route])).toEqual([
      ['profile', '/account/profile'],
      ['personal', '/account'],
    ]);
  });

  it('propose l’espace notaire uniquement si le compte notaire est vérifié', () => {
    const verified = resolveUserMenuLinks(
      makeUser({ role: 'Notaire', isVerified: true }),
      '/notary/cases',
    );
    expect(verified.map((item) => [item.id, item.route, item.isCurrent])).toEqual([
      ['profile', '/account/profile', false],
      ['personal', '/account', false],
      ['professional', '/notary', true],
    ]);

    const unverified = resolveUserMenuLinks(
      makeUser({ role: 'Notaire', isVerified: false }),
      '/',
    );
    expect(unverified.map((item) => item.id)).toEqual(['profile', 'personal']);
  });
});
