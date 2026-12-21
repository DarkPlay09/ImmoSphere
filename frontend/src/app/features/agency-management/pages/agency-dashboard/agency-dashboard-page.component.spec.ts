import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { Subject, of, throwError } from 'rxjs';

import { AgencyDashboardService } from '../../data-access/agency-dashboard.service';
import { AgencyMemberStore } from '../../data-access/agency-member.store';
import { AgencyProfileStore } from '../../data-access/agency-profile.store';
import { AgencyMemberProfile } from '../../models/agency-member-profile.model';
import { AgencyAppointmentItem } from '../../models/agency-appointments.model';
import { AgencyDashboard } from '../../models/agency-dashboard.model';
import { AgencyListing } from '../../models/agency-listings.model';
import { AgencyDashboardPageComponent } from './agency-dashboard-page.component';
import { dashboardStatCards, newRequestsBadgeKey, shortPersonName } from './agency-dashboard-view';

const REQUEST: AgencyAppointmentItem = {
  id: 84,
  dateTimeUtc: '2026-10-16T12:30:00Z',
  durationMinutes: 30,
  status: 'Proposé',
  hasPendingModification: false,
  isOwnListing: true,
  property: {
    id: 100,
    title: 'Appartement lumineux',
    imageUrl: null,
    street: 'Quai de la Meuse',
    number: null,
    postalCode: '4000',
    city: 'Liège',
    price: 285000,
    livingArea: 94,
    peb: 'B',
    transactionType: 'Vente',
  },
  client: { firstName: 'Loick', lastName: 'Carlier', phone: null, email: null },
  agent: { id: 11, firstName: 'Claire', lastName: 'Renard', photoUrl: null },
};

const OWN_LISTING: AgencyListing = {
  id: 25,
  title: 'Appartement terrasse',
  imageUrl: null,
  street: null,
  postalCode: '4000',
  city: 'Liège',
  price: 285000,
  livingArea: 94,
  transactionType: 'Vente',
  publicationStatus: 'Publiee',
  commercialStatus: 'Disponible',
  archived: false,
  lastModifiedUtc: null,
  agent: { id: 8, firstName: 'Noah', lastName: 'Lambert', photoUrl: null },
  isOwnListing: true,
};

const COLLEAGUE_LISTING: AgencyListing = {
  ...OWN_LISTING,
  id: 31,
  title: 'Duplex contemporain',
  publicationStatus: 'Brouillon',
  agent: { id: 11, firstName: 'Claire', lastName: 'Renard', photoUrl: null },
  isOwnListing: false,
};

const DASHBOARD: AgencyDashboard = {
  counts: { activeListings: 32, drafts: 4, pendingVisits: 3, pendingModifications: 2 },
  pendingRequests: [REQUEST],
  listings: [OWN_LISTING, COLLEAGUE_LISTING],
};

const EMPTY_DASHBOARD: AgencyDashboard = {
  counts: { activeListings: 0, drafts: 0, pendingVisits: 0, pendingModifications: 0 },
  pendingRequests: [],
  listings: [],
};

describe('AgencyDashboardPageComponent', () => {
  let harness: RouterTestingHarness;
  let api: { getDashboard: ReturnType<typeof vi.fn> };

  const element = (): HTMLElement => harness.routeNativeElement as HTMLElement;
  const open = async (): Promise<void> => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/agency', AgencyDashboardPageComponent);
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();
  };
  const hrefs = (selector: string): string[] =>
    Array.from(element().querySelectorAll<HTMLAnchorElement>(selector)).map((link) => link.getAttribute('href') ?? '');

  beforeEach(() => {
    api = { getDashboard: vi.fn(() => of(DASHBOARD)) };
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        provideRouter([{ path: 'agency', component: AgencyDashboardPageComponent }]),
        { provide: AgencyDashboardService, useValue: api },
        { provide: AgencyProfileStore, useValue: { profile: signal({ name: 'Immo Meuse (démo)' }) } },
      ],
    });
  });

  it('affiche un squelette pendant le chargement', async () => {
    const pending = new Subject<AgencyDashboard>();
    api.getDashboard.mockReturnValue(pending);

    await open();

    expect(element().querySelectorAll('.agency-dashboard__skeleton').length).toBeGreaterThan(0);
    expect(element().querySelector('.agency-dashboard__live')?.getAttribute('aria-busy')).toBe('true');
    expect(element().querySelector('app-agency-dashboard-stat-card')).toBeNull();
  });

  it('affiche les chiffres, les demandes et les annonces de l’agence avec un seul appel', async () => {
    await open();

    expect(api.getDashboard).toHaveBeenCalledTimes(1);
    const values = Array.from(element().querySelectorAll('.stat-card__value')).map((value) => value.textContent?.trim());
    expect(values).toEqual(['32', '4', '3', '2']);
    expect(element().querySelectorAll('app-agency-dashboard-request-card').length).toBe(1);
    expect(element().querySelector('app-agency-dashboard-request-card')?.textContent).toContain('Loick Carlier');
    expect(element().querySelectorAll('tbody tr').length).toBe(2);
    expect(element().querySelector('tbody tr')?.textContent).toContain('Noah L.');
    expect(element().querySelector('.agency-dashboard__count')?.textContent).toContain(
      'agencyManagement.dashboard.requests.newMany',
    );
  });

  it('relie les cartes et les blocs aux pages existantes', async () => {
    await open();

    expect(hrefs('.stat-card__link')).toEqual([
      '/agency/properties?statut=PUBLIEE',
      '/agency/properties?statut=BROUILLON',
      '/agency/appointments',
      '/agency/appointments',
    ]);
    expect(hrefs('.request-card__action')).toEqual(['/agency/appointments?demande=84', '/properties/100']);
    expect(hrefs('.agency-dashboard__more')).toEqual(['/agency/appointments', '/agency/properties']);
    expect(hrefs('.agency-dashboard__create')).toEqual(['/publier-un-bien']);
  });

  it('ne laisse « Gérer » actif que pour les annonces du gestionnaire', async () => {
    await open();

    const [own, colleague] = Array.from(element().querySelectorAll('.dashboard-listings__manage'));
    expect(own.tagName).toBe('A');
    expect(colleague.getAttribute('aria-disabled')).toBe('true');
  });

  it('ouvre le menu « Autres actions » d’une annonce publiée et propose Voir, Modifier et Dépublier', async () => {
    await open();

    const trigger = element().querySelector<HTMLButtonElement>('.listing-menu__trigger')!;
    expect(trigger.getAttribute('aria-haspopup')).toBe('menu');
    expect(trigger.getAttribute('aria-disabled')).toBeNull();

    trigger.click();
    harness.detectChanges();

    const items = Array.from(element().querySelectorAll<HTMLElement>('.listing-menu__item')).map((el) =>
      el.textContent?.trim(),
    );
    expect(items).toContain('agencyManagement.dashboard.listings.menu.view');
    expect(items).toContain('agencyManagement.dashboard.listings.menu.edit');
    expect(items).toContain('agencyManagement.dashboard.listings.menu.unpublish');
  });

  it('affiche des compteurs à 0 et des messages vides pour une agence sans données', async () => {
    api.getDashboard.mockReturnValue(of(EMPTY_DASHBOARD));

    await open();

    const values = Array.from(element().querySelectorAll('.stat-card__value')).map((value) => value.textContent?.trim());
    expect(values).toEqual(['0', '0', '0', '0']);
    expect(element().querySelectorAll('app-empty-state').length).toBe(2);
    expect(element().querySelector('.agency-dashboard__count')).toBeNull();
    expect(element().querySelector('table')).toBeNull();
  });

  it('affiche l’erreur et recharge avec « Réessayer »', async () => {
    api.getDashboard.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 500 })));

    await open();
    expect(element().querySelector('app-alert')).not.toBeNull();

    element().querySelector<HTMLButtonElement>('.agency-dashboard__retry')!.click();
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(api.getDashboard).toHaveBeenCalledTimes(2);
    expect(element().querySelector('app-alert')).toBeNull();
    expect(element().querySelectorAll('app-agency-dashboard-stat-card').length).toBe(4);
  });

  it('adapte les textes et reprend le nom d’agence du membre pour un agent simple', async () => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        provideRouter([{ path: 'agency', component: AgencyDashboardPageComponent }]),
        { provide: AgencyDashboardService, useValue: api },
        { provide: AgencyProfileStore, useValue: { profile: signal(null) } },
        {
          provide: AgencyMemberStore,
          useValue: {
            member: signal({ isManager: false, agency: { id: 1, name: 'Immo Meuse (démo)' } } as AgencyMemberProfile),
            isManager: signal(false),
          },
        },
      ],
    });

    await open();

    expect(element().querySelector('.agency-dashboard__intro p')?.textContent).toContain(
      'agencyManagement.dashboard.welcomeAgent',
    );
    expect(element().textContent).toContain('agencyManagement.dashboard.listings.descriptionAgent');
  });
});

describe('agency-dashboard-view', () => {
  it('abrège le nom de l’agent comme la maquette', () => {
    expect(shortPersonName('Thomas', 'Dupont')).toBe('Thomas D.');
    expect(shortPersonName('Thomas', '  ')).toBe('Thomas');
  });

  it('adapte la pastille des nouvelles demandes et la masque à 0', () => {
    expect(newRequestsBadgeKey(0)).toBeNull();
    expect(newRequestsBadgeKey(1)).toBe('agencyManagement.dashboard.requests.newOne');
    expect(newRequestsBadgeKey(3)).toBe('agencyManagement.dashboard.requests.newMany');
  });

  it('associe chaque compteur à sa carte', () => {
    const cards = dashboardStatCards(DASHBOARD.counts);
    expect(cards.map((card) => [card.id, card.value])).toEqual([
      ['activeListings', 32],
      ['drafts', 4],
      ['pendingVisits', 3],
      ['pendingModifications', 2],
    ]);
  });
});
