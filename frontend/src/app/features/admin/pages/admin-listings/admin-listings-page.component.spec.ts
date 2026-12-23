import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { BehaviorSubject, of, throwError } from 'rxjs';

import { AdminCountersStore } from '../../data-access/admin-counters.store';
import { AdminListingsApiService } from '../../data-access/admin-listings-api.service';
import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type { AdminListingsPage } from '../../models/admin-listings.model';
import type { ReportedListingsPage } from '../../models/admin-moderation.model';
import { AdminListingsPageComponent } from './admin-listings-page.component';
import { defaultAdminListingsFilters, hasActiveListingFilters } from './admin-listings-view';

const PAGE: AdminListingsPage = {
  items: [
    {
      bienId: 101,
      reference: 'AN-0101',
      titre: 'Villa Namur',
      localite: 'Namur',
      codePostal: '5000',
      imageUrl: '/uploads/villa.webp',
      prix: 420000,
      annonceurNom: 'Agence Alpha',
      agenceId: 1,
      agenceNom: 'Agence Alpha',
      typeAnnonceur: 'agence',
      etat: 'publiee',
      datePublicationUtc: '2026-12-10T09:00:00Z',
      nombreSignalements: 0,
    },
    {
      bienId: 102,
      reference: 'AN-0102',
      titre: 'Studio signalé',
      localite: 'Liège',
      codePostal: '4000',
      imageUrl: null,
      prix: 150000,
      annonceurNom: 'Marc Dupont',
      agenceId: null,
      agenceNom: null,
      typeAnnonceur: 'particulier',
      etat: 'vendu',
      datePublicationUtc: '2026-12-08T09:00:00Z',
      nombreSignalements: 2,
    },
  ],
  totalCount: 2,
  page: 1,
  pageSize: 10,
  totalPages: 1,
  agences: [{ id: 1, nom: 'Agence Alpha' }],
};

const REPORTED_PAGE: ReportedListingsPage = {
  items: [
    {
      bienId: 102,
      reference: 'AN-0102',
      titre: 'Studio signalé',
      localite: 'Liège',
      codePostal: '4000',
      imageUrl: '/images/properties/demo/studio.png',
      prix: 150000,
      annonceurNom: 'Marc Dupont',
      typeAnnonceur: 'particulier',
      motifPrincipal: 'MISLEADING_CONTENT',
      nombreSignalements: 2,
      priorite: 'haute',
      dernierSignalementUtc: '2026-12-08T09:00:00Z',
      statut: 'a_examiner',
      decision: null,
    },
  ],
  totalCount: 1,
  page: 1,
  pageSize: 10,
  totalPages: 1,
  compteurs: { aExaminer: 3, retirees: 1 },
};

describe('AdminListingsPageComponent', () => {
  let fixture: ComponentFixture<AdminListingsPageComponent>;
  let queryParamMap$: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let api: {
    getListings: ReturnType<typeof vi.fn>;
    deleteListing: ReturnType<typeof vi.fn>;
  };
  let moderationApi: {
    getReportedListings: ReturnType<typeof vi.fn>;
    getReportedListingDetail: ReturnType<typeof vi.fn>;
  };
  let countersStore: {
    counters: ReturnType<typeof vi.fn>;
    refresh: ReturnType<typeof vi.fn>;
  };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const render = async (): Promise<void> => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    queryParamMap$ = new BehaviorSubject(convertToParamMap({}));
    api = {
      getListings: vi.fn(() => of(PAGE)),
      deleteListing: vi.fn(() =>
        of({ motif: 'Retrait administratif', dateTraitementUtc: '2026-12-20T10:00:00Z' }),
      ),
    };
    moderationApi = {
      getReportedListings: vi.fn(() => of(REPORTED_PAGE)),
      getReportedListingDetail: vi.fn(() => of()),
    };
    countersStore = {
      counters: vi.fn(() => ({
        demandesPro: 0,
        utilisateursSignales: 0,
        annoncesSignalees: 3,
        avisSignales: 0,
      })),
      refresh: vi.fn(),
    };
    TestBed.configureTestingModule({
      imports: [AdminListingsPageComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: ActivatedRoute, useValue: { queryParamMap: queryParamMap$.asObservable() } },
        { provide: AdminListingsApiService, useValue: api },
        { provide: AdminModerationApiService, useValue: moderationApi },
        { provide: AdminCountersStore, useValue: countersStore },
      ],
    });
    fixture = TestBed.createComponent(AdminListingsPageComponent);
  });

  it('affiche toutes les annonces, les agences dans le filtre et le nombre de signalements', async () => {
    await render();

    expect(api.getListings).toHaveBeenCalledTimes(1);
    const rows = element().querySelectorAll('.admin-all-listings__row');
    expect(rows.length).toBe(2);
    expect(element().textContent).toContain('Villa Namur');
    expect(element().textContent).toContain('Agence Alpha');
    expect(element().textContent).toContain('admin.allListings.noReports');
    expect(element().textContent).toContain('admin.moderation.reportsCountPlural');
  });

  it('filtre par état, agence et signalement puis réinitialise les filtres', async () => {
    await render();

    const stateSelect = element().querySelector<HTMLSelectElement>('#admin-all-listings-state')!;
    stateSelect.value = 'vendu';
    stateSelect.dispatchEvent(new Event('change'));
    await render();

    const agencySelect = element().querySelector<HTMLSelectElement>('#admin-all-listings-agency')!;
    agencySelect.value = '1';
    agencySelect.dispatchEvent(new Event('change'));
    await render();

    const reportsSelect = element().querySelector<HTMLSelectElement>('#admin-all-listings-reports')!;
    reportsSelect.value = 'non_signalees';
    reportsSelect.dispatchEvent(new Event('change'));
    await render();

    expect(api.getListings).toHaveBeenLastCalledWith({
      query: '',
      etat: 'vendu',
      agenceId: 1,
      signalement: 'non_signalees',
      page: 1,
      pageSize: 10,
    });

    element().querySelector<HTMLButtonElement>('.admin-all-listings__reset-btn')!.click();
    await render();
    expect(api.getListings).toHaveBeenLastCalledWith(defaultAdminListingsFilters());
  });

  it('demande confirmation avant de supprimer une annonce non signalée puis recharge la liste', async () => {
    await render();

    const deleteButtons = element().querySelectorAll<HTMLButtonElement>('.admin-all-listings__delete-btn');
    deleteButtons[0].click();
    await render();

    expect(api.deleteListing).not.toHaveBeenCalled();
    expect(fixture.componentInstance.listingToDelete()?.bienId).toBe(101);

    fixture.componentInstance.confirmDelete();
    await render();

    expect(api.deleteListing).toHaveBeenCalledWith(101, '');
    expect(fixture.componentInstance.listingToDelete()).toBeNull();
    expect(element().textContent).toContain('admin.allListings.notices.deleted');
    expect(api.getListings).toHaveBeenCalledTimes(2);
  });

  it('affiche l’erreur 404 dans la modale si l’annonce a déjà été supprimée et recharge la liste', async () => {
    api.deleteListing.mockReturnValueOnce(
      throwError(() => new HttpErrorResponse({ status: 404, error: { code: 'LISTING_NOT_FOUND' } })),
    );
    await render();

    fixture.componentInstance.askDelete(PAGE.items[0]);
    await render();
    fixture.componentInstance.confirmDelete();
    await render();

    expect(element().textContent).toContain('admin.moderation.errors.listingNotFound');
    expect(api.getListings).toHaveBeenCalledTimes(2);
  });

  it('détecte correctement la présence de filtres actifs', () => {
    expect(hasActiveListingFilters(defaultAdminListingsFilters())).toBe(false);
    expect(hasActiveListingFilters({ ...defaultAdminListingsFilters(), signalement: 'non_signalees' })).toBe(true);
    expect(hasActiveListingFilters({ ...defaultAdminListingsFilters(), agenceId: 3 })).toBe(true);
  });

  it('rend chaque annonce publique consultable sans aucun bouton de modification et conserve la suppression', async () => {
    await render();

    const listingLinks = Array.from(
      element().querySelectorAll<HTMLAnchorElement>('.admin-all-listings__listing-link'),
    );
    expect(listingLinks).toHaveLength(2);
    expect(listingLinks[0].getAttribute('href')).toBe('/properties/101');
    expect(listingLinks[1].getAttribute('href')).toBe('/properties/102');

    expect(element().querySelectorAll('.admin-all-listings__edit-btn')).toHaveLength(0);
    expect(element().querySelectorAll('a[href*="/publier-un-bien"]')).toHaveLength(0);

    const deleteButtons = Array.from(
      element().querySelectorAll<HTMLButtonElement>('.admin-all-listings__delete-btn'),
    );
    expect(deleteButtons).toHaveLength(2);
    expect(deleteButtons[0].getAttribute('title')).toBe('admin.allListings.actions.delete');
    expect(deleteButtons[0].getAttribute('aria-label')).toBe('admin.allListings.actions.deleteAria');
    expect(deleteButtons[0].querySelector('.material-symbols-outlined')?.textContent?.trim()).toBe('delete');
  });

  it("n'ouvre pas l'éditeur de publication pour un brouillon ou une annonce retirée", async () => {
    api.getListings.mockReturnValueOnce(
      of({
        ...PAGE,
        items: [{ ...PAGE.items[0], bienId: 205, etat: 'brouillon' }],
        totalCount: 1,
      }),
    );

    await render();

    expect(element().querySelectorAll('.admin-all-listings__listing-link')).toHaveLength(0);
    expect(element().querySelectorAll('a[href*="/publier-un-bien"]')).toHaveLength(0);
    expect(element().querySelectorAll('.admin-all-listings__delete-btn')).toHaveLength(1);
  });

  it('affiche le badge des annonces signalées et bascule vers l’onglet Signalées avec ses détails de modération', async () => {
    await render();

    const badge = element().querySelector('.admin-all-listings__tab-badge');
    expect(badge?.textContent?.trim()).toBe('3');

    const tabs = element().querySelectorAll<HTMLButtonElement>('.admin-all-listings__tab');
    expect(tabs).toHaveLength(2);
    tabs[1].click();
    await render();

    expect(fixture.componentInstance.activeTab()).toBe('reported');
    expect(moderationApi.getReportedListings).toHaveBeenCalledTimes(1);
    expect(element().querySelector('app-admin-reported-listings-page')).not.toBeNull();
    expect(element().querySelector('.admin-listings__header')).toBeNull();
    expect(element().querySelector('.admin-listings__reason-pill')).not.toBeNull();
    expect(element().querySelector('.admin-listings__thumb')).not.toBeNull();
  });

  it('ouvre directement l’onglet Signalées lorsque le paramètre de requête tab=reported est présent', async () => {
    queryParamMap$.next(convertToParamMap({ tab: 'reported' }));
    await render();

    expect(fixture.componentInstance.activeTab()).toBe('reported');
    expect(element().querySelector('app-admin-reported-listings-page')).not.toBeNull();
  });
});
