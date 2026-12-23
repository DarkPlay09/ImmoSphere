import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AdminListingsApiService } from '../../data-access/admin-listings-api.service';
import type { AdminListingsPage } from '../../models/admin-listings.model';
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

describe('AdminListingsPageComponent', () => {
  let fixture: ComponentFixture<AdminListingsPageComponent>;
  let api: {
    getListings: ReturnType<typeof vi.fn>;
    deleteListing: ReturnType<typeof vi.fn>;
  };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const render = async (): Promise<void> => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    api = {
      getListings: vi.fn(() => of(PAGE)),
      deleteListing: vi.fn(() =>
        of({ motif: 'Retrait administratif', dateTraitementUtc: '2026-12-20T10:00:00Z' }),
      ),
    };
    TestBed.configureTestingModule({
      imports: [AdminListingsPageComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AdminListingsApiService, useValue: api },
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
});
