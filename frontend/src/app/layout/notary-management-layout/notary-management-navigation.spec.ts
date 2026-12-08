import { describe, expect, it } from 'vitest';

import { NOTARY_MANAGEMENT_ROOT, NOTARY_MANAGEMENT_SECTIONS } from './notary-management-navigation';

describe('Notary management navigation', () => {
  const links = NOTARY_MANAGEMENT_SECTIONS.flatMap((section) => section.links);

  it('should contain two navigation sections', () => {
    expect(NOTARY_MANAGEMENT_SECTIONS).toHaveLength(2);
  });

  it('should contain the expected navigation links', () => {
    expect(links.map((link) => link.id)).toEqual([
      'dashboard',
      'requests',
      'clients',
      'cases',
      'subscription',
      'profile',
    ]);
  });

  it('should use unique navigation identifiers', () => {
    const ids = links.map((link) => link.id);

    expect(new Set(ids).size).toBe(ids.length);
  });

  it('should configure the dashboard root route', () => {
    const dashboard = links.find((link) => link.id === 'dashboard');

    expect(dashboard?.route).toBe(NOTARY_MANAGEMENT_ROOT);
    expect(dashboard?.exact).toBe(true);
  });

  it('should reuse the existing profile page', () => {
    const profile = links.find((link) => link.id === 'profile');

    expect(profile?.route).toBe('/account/profile');
  });

  it('should disable navigation to unfinished pages', () => {
    const unfinishedPages = ['cases', 'subscription'];

    for (const id of unfinishedPages) {
      expect(links.find((link) => link.id === id)?.route).toBeNull();
    }
  });

  it('should provide a translation key and an icon', () => {
    for (const link of links) {
      expect(link.labelKey).toMatch(/^notaryManagement\.navigation\./);

      expect(link.iconSrc).toMatch(/^icons\/notary-management\/.*\.svg$/);
    }
  });

  it('should provide the requests route', () => {
    const requests = links.find((link) => link.id === 'requests');

    expect(requests?.route).toBe('/notary/requests');

    expect(requests?.exact).toBe(false);
  });

  it('should provide the clients route', () => {
    const clients = links.find((link) => link.id === 'clients');

    expect(clients?.route).toBe('/notary/clients');

    expect(clients?.exact).toBe(false);
  });
});
