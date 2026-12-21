import { describe, expect, it } from 'vitest';

import { accountNavigationFor } from './account-navigation';

describe('Navigation du compte', () => {
  it('organise les liens du particulier en trois catégories', () => {
    const sections = accountNavigationFor('Client', 0);

    expect(sections.map((section) => section.id)).toEqual(['activity', 'project', 'account']);

    expect(sections.map((section) => section.links.map((link) => link.id))).toEqual([
      ['dashboard', 'appointments', 'reviews'],
      ['favorites', 'cases', 'properties', 'simulator'],
      ['profile', 'subscription'],
    ]);
  });

  it('limite les liens actifs aux pages disponibles du compte', () => {
    const links = accountNavigationFor('Client', 0).flatMap((section) => section.links);

    expect(links.filter((link) => !link.route).map((link) => link.id)).toEqual(['cases']);

    expect(links.find((link) => link.id === 'simulator')?.route).toBe(
      '/account/acquisition-simulator',
    );

    expect(links.find((link) => link.id === 'favorites')?.count).toBe(0);
  });

  it.each(['Agent immobilier', 'Agent gestionnaire', 'Notaire'])(
    'masque l’abonnement particulier pour le rôle %s',
    (role) => {
      const account = accountNavigationFor(role, 2).find((section) => section.id === 'account');

      expect(account?.links.map((link) => link.id)).toEqual(['profile']);
    },
  );
});
