import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AgencyListingsOptionsService } from '../../data-access/agency-listings-options.service';
import { AgencyListingsService } from '../../data-access/agency-listings.service';
import { AgencyMemberStore } from '../../data-access/agency-member.store';
import { AgencyListing, AgencyListingsFilters, AgencyListingsPage } from '../../models/agency-listings.model';
import { AgencyMemberProfile } from '../../models/agency-member-profile.model';
import { AgencyListingsPageComponent } from './agency-listings-page.component';
import { canManageListing, listingLocation, pageRange, pricePerSquareMeter } from './agency-listings-view';

const OWN_LISTING: AgencyListing = {
  id: 25,
  title: 'Villa au bord de l’eau',
  imageUrl: null,
  street: 'Quai de la Meuse',
  postalCode: '4000',
  city: 'Liège',
  price: 285000,
  livingArea: 115,
  transactionType: 'Vente',
  publicationStatus: 'Publiee',
  commercialStatus: 'Disponible',
  archived: false,
  lastModifiedUtc: '2026-10-14T08:00:00Z',
  agent: { id: 8, firstName: 'Noah', lastName: 'Lambert', photoUrl: null },
  isOwnListing: true,
};

const COLLEAGUE_LISTING: AgencyListing = {
  ...OWN_LISTING,
  id: 31,
  title: 'Duplex avec terrasse',
  price: 1150,
  transactionType: 'Location',
  publicationStatus: 'Brouillon',
  commercialStatus: null,
  agent: { id: 11, firstName: 'Claire', lastName: 'Renard', photoUrl: null },
  isOwnListing: false,
};

const PAGE: AgencyListingsPage = {
  items: [OWN_LISTING, COLLEAGUE_LISTING],
  total: 2,
  page: 1,
  pageSize: 10,
  counts: { all: 2, published: 1, drafts: 1, withdrawn: 0, archived: 0 },
  indicators: { active: 1, underOption: 0, drafts: 1, soldThisQuarter: 0 },
};

const EMPTY_PAGE: AgencyListingsPage = { ...PAGE, items: [], total: 0 };

describe('AgencyListingsPageComponent', () => {
  let harness: RouterTestingHarness;
  let api: {
    getListings: ReturnType<typeof vi.fn>;
    reassignAgent: ReturnType<typeof vi.fn>;
    cancelSale: ReturnType<typeof vi.fn>;
  };

  const element = (): HTMLElement => harness.routeNativeElement as HTMLElement;
  const rows = (): HTMLTableRowElement[] => Array.from(element().querySelectorAll<HTMLTableRowElement>('tbody tr'));
  const lastFilters = (): AgencyListingsFilters => api.getListings.mock.calls.at(-1)![0] as AgencyListingsFilters;
  const open = async (url = '/agency/properties'): Promise<void> => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url, AgencyListingsPageComponent);
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();
  };
  const choose = async (selector: string, value: string): Promise<void> => {
    const select = element().querySelector<HTMLSelectElement>(selector)!;
    select.value = value;
    select.dispatchEvent(new Event('change'));
    harness.detectChanges();
    await harness.fixture.whenStable();
  };

  beforeEach(() => {
    api = {
      getListings: vi.fn(() => of(PAGE)),
      reassignAgent: vi.fn(() => of(undefined)),
      cancelSale: vi.fn(() => of(undefined)),
    };
    const options = {
      getOptions: () =>
        of({
          agents: [
            { id: 8, label: 'Noah Lambert' },
            { id: 11, label: 'Claire Renard' },
          ],
          activeAgents: [
            { id: 8, label: 'Noah Lambert' },
            { id: 11, label: 'Claire Renard' },
          ],
          transactionTypes: [{ id: 1, label: 'Vente' }],
          propertyTypes: [{ id: 2, label: 'Maison' }],
        }),
    };
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        provideRouter([{ path: 'agency/properties', component: AgencyListingsPageComponent }]),
        { provide: AgencyListingsService, useValue: api },
        { provide: AgencyListingsOptionsService, useValue: options },
      ],
    });
  });

  it('affiche les annonces de l’agence avec leur agent responsable', async () => {
    await open();

    expect(lastFilters()).toEqual({
      query: '',
      tab: null,
      agentId: null,
      transactionTypeId: null,
      propertyTypeId: null,
      sort: 'RECENTES',
      page: 1,
    });
    expect(rows().length).toBe(2);
    expect(rows()[0].textContent).toContain('Villa au bord de l’eau');
    expect(rows()[0].textContent).toContain('Noah Lambert');
    expect(rows()[1].textContent).toContain('Claire Renard');
    expect(rows()[1].textContent).toContain('agencyManagement.listings.perMonth');
  });

  // B6 : « Gérer » reste visible quand le tableau défile horizontalement.
  it('colle la colonne « Actions » à droite, en-tête et lignes', async () => {
    await open();

    const header = element().querySelector<HTMLElement>('.agency-listings__th--end')!;
    const cells = Array.from(element().querySelectorAll<HTMLElement>('.listing-row__cell--end'));
    expect(cells).toHaveLength(2);
    for (const cell of [header, ...cells]) {
      expect(getComputedStyle(cell).position).toBe('sticky');
      expect(getComputedStyle(cell).right).toBe('0px');
    }
    expect(element().querySelector('.agency-listings__col--property')?.getAttribute('style')).toBeNull();
  });

  it('applique le filtre par agent reçu dans l’adresse (lien de la page Équipe)', async () => {
    await open('/agency/properties?agent=11');

    expect(lastFilters().agentId).toBe(11);
    expect(element().querySelector<HTMLSelectElement>('#agency-listings-agent')!.value).toBe('11');

    await harness.navigateByUrl('/agency/properties', AgencyListingsPageComponent);
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(lastFilters().agentId).toBeNull();
    expect(element().querySelector<HTMLSelectElement>('#agency-listings-agent')!.value).toBe('');
  });

  it('ouvre l’onglet reçu dans l’adresse (liens du tableau de bord)', async () => {
    await open('/agency/properties?statut=BROUILLON');

    expect(lastFilters().tab).toBe('BROUILLON');
  });

  it('ignore un onglet inconnu reçu dans l’adresse', async () => {
    await open('/agency/properties?statut=INCONNU');

    expect(lastFilters().tab).toBeNull();
  });

  it('filtre par agent et revient à la première page', async () => {
    api.getListings.mockReturnValue(of({ ...PAGE, total: 25 }));
    await open();
    element().querySelectorAll<HTMLButtonElement>('.listings-pagination__button--page')[1].click();
    harness.detectChanges();
    expect(lastFilters().page).toBe(2);

    await choose('#agency-listings-agent', '11');

    expect(lastFilters()).toEqual(expect.objectContaining({ agentId: 11, page: 1 }));
  });

  it('change d’onglet et de tri', async () => {
    await open();
    const tabs = element().querySelectorAll<HTMLButtonElement>('.listings-filters__tab');

    tabs[2].click();
    await choose('#agency-listings-sort', 'PRIX_DECROISSANT');

    expect(lastFilters()).toEqual(expect.objectContaining({ tab: 'BROUILLON', sort: 'PRIX_DECROISSANT' }));
    expect(tabs[2].getAttribute('aria-pressed')).toBe('true');
  });

  it('affiche l’état vide quand l’agence n’a aucune annonce, et « aucun résultat » avec un filtre', async () => {
    api.getListings.mockReturnValue(of(EMPTY_PAGE));

    await open();
    expect(element().querySelector('table')).toBeNull();
    expect(element().textContent).toContain('agencyManagement.listings.empty.title');

    await choose('#agency-listings-agent', '8');
    harness.detectChanges();
    expect(element().textContent).toContain('agencyManagement.listings.noResult.title');
  });

  it('affiche l’erreur puis recharge avec « Réessayer »', async () => {
    api.getListings.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 500 })));

    await open();
    expect(element().textContent).toContain('agencyManagement.listings.errors.load');

    element().querySelector<HTMLButtonElement>('.agency-listings__retry')!.click();
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(api.getListings).toHaveBeenCalledTimes(2);
    expect(rows().length).toBe(2);
  });

  const openRowMenu = (rowIndex: number): HTMLElement[] => {
    const trigger = rows()[rowIndex].querySelector<HTMLButtonElement>('.listing-menu__trigger')!;
    trigger.click();
    harness.detectChanges();
    return Array.from(rows()[rowIndex].querySelectorAll<HTMLElement>('[role="menuitem"]'));
  };

  it('regroupe les actions dans un menu ⋮ sans doublons sur la ligne et bloque Modifier sur un bien vendu', async () => {
    const soldListing: AgencyListing = { ...OWN_LISTING, id: 40, commercialStatus: 'Vendu' };
    api.getListings.mockReturnValue(of({ ...PAGE, items: [OWN_LISTING, COLLEAGUE_LISTING, soldListing], total: 3 }));
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        provideRouter([{ path: 'agency/properties', component: AgencyListingsPageComponent }]),
        { provide: AgencyListingsService, useValue: api },
        {
          provide: AgencyListingsOptionsService,
          useValue: {
            getOptions: () =>
              of({
                agents: [{ id: 8, label: 'Noah Lambert' }],
                activeAgents: [{ id: 8, label: 'Noah Lambert' }],
                transactionTypes: [],
                propertyTypes: [],
              }),
          },
        },
        {
          provide: AgencyMemberStore,
          useValue: {
            member: signal({ isManager: true, agency: { id: 1, name: 'Immo Meuse' } } as AgencyMemberProfile),
            isManager: signal(true),
          },
        },
      ],
    });

    await open();

    // Aucune action en ligne dupliquée sur les lignes du tableau.
    expect(element().querySelector('.listing-row__reassign')).toBeNull();
    expect(element().querySelector('.listing-row__manage')).toBeNull();
    expect(element().querySelector('.listing-row__view')).toBeNull();
    expect(element().querySelector('.listing-row__cancel-sale')).toBeNull();

    // Ligne 0 (publiée, non vendue) : Voir, Modifier, Changer l'agent responsable.
    const ownItems = openRowMenu(0);
    expect(ownItems).toHaveLength(3);
    expect((ownItems[0] as HTMLAnchorElement).getAttribute('href')).toBe('/properties/25');
    expect((ownItems[1] as HTMLAnchorElement).getAttribute('href')).toBe('/publier-un-bien?draftId=25');
    expect(ownItems[2].textContent).toContain('agencyManagement.dashboard.listings.menu.reassign');

    // Ligne 1 (brouillon collègue) : Modifier et Changer l'agent responsable.
    const colleagueItems = openRowMenu(1);
    expect(colleagueItems).toHaveLength(2);
    expect((colleagueItems[0] as HTMLAnchorElement).getAttribute('href')).toBe('/publier-un-bien?draftId=31');
    expect(colleagueItems[1].textContent).toContain('agencyManagement.dashboard.listings.menu.reassign');

    // Ligne 2 (vendue) : pas de Modifier, mais Voir, Changer l'agent, Annuler la vente.
    const soldItems = openRowMenu(2);
    expect(soldItems.some((item) => item.getAttribute('href')?.includes('/publier-un-bien'))).toBe(false);
    expect(soldItems.some((item) => item.textContent?.includes('agencyManagement.dashboard.listings.menu.cancelSale'))).toBe(true);
  });

  it('ne permet à un agent simple de gérer que ses propres annonces depuis le menu ⋮', async () => {
    await open();

    const ownItems = openRowMenu(0);
    expect(ownItems).toHaveLength(2);
    expect((ownItems[0] as HTMLAnchorElement).getAttribute('href')).toBe('/properties/25');
    expect((ownItems[1] as HTMLAnchorElement).getAttribute('href')).toBe('/publier-un-bien?draftId=25');

    // Ligne 1 (brouillon d'un collègue) : aucune action disponible pour un agent simple.
    const colleagueTrigger = rows()[1].querySelector<HTMLButtonElement>('.listing-menu__trigger')!;
    expect(colleagueTrigger.getAttribute('aria-disabled')).toBe('true');
  });

  it('adapte le texte d’introduction et masque le filtre par agent pour un agent simple', async () => {
    const getOptions = vi.fn(() =>
      of({
        agents: [],
        transactionTypes: [{ id: 1, label: 'Vente' }],
        propertyTypes: [{ id: 2, label: 'Maison' }],
      }),
    );
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        provideRouter([{ path: 'agency/properties', component: AgencyListingsPageComponent }]),
        { provide: AgencyListingsService, useValue: api },
        { provide: AgencyListingsOptionsService, useValue: { getOptions } },
        {
          provide: AgencyMemberStore,
          useValue: {
            member: signal({ isManager: false, agency: { id: 1, name: 'Immo Meuse' } } as AgencyMemberProfile),
            isManager: signal(false),
          },
        },
      ],
    });

    await open();

    expect(getOptions).toHaveBeenCalledWith(false);
    expect(element().querySelector('.agency-listings__intro p')?.textContent).toContain(
      'agencyManagement.listings.descriptionAgent',
    );
    expect(element().querySelector('#agency-listings-agent')).toBeNull();
    expect(element().querySelector('.listing-row__reassign')).toBeNull();
  });

  it('permet au gestionnaire de réattribuer une annonce à un autre agent actif depuis le menu ⋮', async () => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        provideRouter([{ path: 'agency/properties', component: AgencyListingsPageComponent }]),
        { provide: AgencyListingsService, useValue: api },
        {
          provide: AgencyListingsOptionsService,
          useValue: {
            getOptions: () =>
              of({
                agents: [
                  { id: 8, label: 'Noah Lambert' },
                  { id: 11, label: 'Claire Renard' },
                ],
                activeAgents: [
                  { id: 8, label: 'Noah Lambert' },
                  { id: 11, label: 'Claire Renard' },
                ],
                transactionTypes: [],
                propertyTypes: [],
              }),
          },
        },
        {
          provide: AgencyMemberStore,
          useValue: {
            member: signal({ isManager: true, agency: { id: 1, name: 'Immo Meuse' } } as AgencyMemberProfile),
            isManager: signal(true),
          },
        },
      ],
    });

    await open();

    const items = openRowMenu(0);
    const reassignBtn = items.find((item) =>
      item.textContent?.includes('agencyManagement.dashboard.listings.menu.reassign'),
    ) as HTMLButtonElement;
    reassignBtn.click();
    harness.detectChanges();

    const select = element().querySelector<HTMLSelectElement>('#reassign-agent-select')!;
    select.value = '11';
    select.dispatchEvent(new Event('change'));
    harness.detectChanges();

    element().querySelector<HTMLButtonElement>('.reassign-dialog__btn--confirm')!.click();
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(api.reassignAgent).toHaveBeenCalledWith(25, 11);
    expect(element().textContent).toContain('agencyManagement.listings.reassign.success');
  });

  it('permet au gestionnaire d’annuler la vente d’un bien vendu depuis le menu ⋮', async () => {
    const soldListing: AgencyListing = { ...OWN_LISTING, id: 40, commercialStatus: 'Vendu' };
    api.getListings.mockReturnValue(of({ ...PAGE, items: [soldListing], total: 1 }));
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        provideRouter([{ path: 'agency/properties', component: AgencyListingsPageComponent }]),
        { provide: AgencyListingsService, useValue: api },
        {
          provide: AgencyListingsOptionsService,
          useValue: { getOptions: () => of({ agents: [], activeAgents: [], transactionTypes: [], propertyTypes: [] }) },
        },
        {
          provide: AgencyMemberStore,
          useValue: {
            member: signal({ isManager: true, agency: { id: 1, name: 'Immo Meuse' } } as AgencyMemberProfile),
            isManager: signal(true),
          },
        },
      ],
    });

    await open();

    const items = openRowMenu(0);
    const cancelBtn = items.find((item) =>
      item.textContent?.includes('agencyManagement.dashboard.listings.menu.cancelSale'),
    ) as HTMLButtonElement;
    cancelBtn.click();
    harness.detectChanges();
    element().querySelector<HTMLButtonElement>('.cancel-sale-dialog__btn--confirm')!.click();
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(api.cancelSale).toHaveBeenCalledWith(40);
    expect(element().textContent).toContain('agencyManagement.listings.cancelSale.success');
  });
});

describe('agency-listings-view', () => {
  it('calcule le prix au m² d’une vente seulement', () => {
    expect(pricePerSquareMeter(OWN_LISTING)).toBe(2478);
    expect(pricePerSquareMeter(COLLEAGUE_LISTING)).toBeNull();
    expect(pricePerSquareMeter({ ...OWN_LISTING, livingArea: null })).toBeNull();
  });

  it('compose l’adresse comme la maquette, sans rue masquée', () => {
    expect(listingLocation(OWN_LISTING)).toBe('Liège 4000 - Quai de la Meuse');
    expect(listingLocation({ ...OWN_LISTING, street: null })).toBe('Liège 4000');
  });

  it('borne l’intervalle affiché à la dernière page', () => {
    expect(pageRange(4, 10, 36)).toEqual({ from: 31, to: 36, total: 36 });
    expect(pageRange(1, 10, 0)).toEqual({ from: 0, to: 0, total: 0 });
  });

  it('applique les droits de modification selon le rôle et l’état vendu', () => {
    const sold: AgencyListing = { ...OWN_LISTING, commercialStatus: 'Vendu' };
    expect(canManageListing(COLLEAGUE_LISTING, true)).toBe(true);
    expect(canManageListing(COLLEAGUE_LISTING, false)).toBe(false);
    expect(canManageListing(OWN_LISTING, false)).toBe(true);
    expect(canManageListing(sold, true)).toBe(false);
    expect(canManageListing(sold, false)).toBe(false);
  });
});
