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

  // US 26.11 : l'agent simple garde Tableau de bord, Mes annonces, Rendez-vous et Mon profil,
  // sans Équipe, Avis clients, Informations de l'agence ni Abonnement.
  it('masque les pages réservées au gestionnaire pour l’agent simple', () => {
    const sections = agencyNavigationFor(false);

    expect(sections.map((section) => section.id)).toEqual(['main', 'account']);
    expect(linkIds(false)).toEqual(['dashboard', 'listings', 'appointments', 'profile']);
  });

  it('mène « Mon profil » à la page de l’espace agence, et non au profil générique', () => {
    const profile = agencyNavigationFor(false)
      .flatMap((section) => section.links)
      .find((link) => link.id === 'profile');

    expect(profile?.route).toBe('/agency/profile');
  });
});
