import { agencyNavigationFor } from './agency-management-navigation';

describe('agencyNavigationFor', () => {
  const linkIds = (isManager: boolean) =>
    agencyNavigationFor(isManager).flatMap((section) => section.links.map((link) => link.id));

  it('montre tout le menu au gestionnaire, avec « Mon profil » sous « Abonnement »', () => {
    expect(linkIds(true)).toEqual([
      'dashboard',
      'listings',
      'appointments',
      'team',
      'reviews',
      'information',
      'subscription',
      'profile',
    ]);
  });

  // US 26.10 : l'agent simple ne voit ni Équipe, ni Avis clients, ni Informations, ni Abonnement.
  it('réduit le menu de l’agent simple à « Mon profil », dans la section « Compte professionnel »', () => {
    const sections = agencyNavigationFor(false);

    expect(sections.map((section) => section.id)).toEqual(['account']);
    expect(linkIds(false)).toEqual(['profile']);
  });

  it('mène « Mon profil » à la page de l’espace agence, et non au profil générique', () => {
    const profile = agencyNavigationFor(false)[0].links[0];

    expect(profile.route).toBe('/agency/profile');
  });
});
