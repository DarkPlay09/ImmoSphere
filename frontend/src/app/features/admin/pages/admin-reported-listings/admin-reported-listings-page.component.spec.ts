import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { environment } from '../../../../../../environments/environments';
import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type { ReportedListingsPage } from '../../models/admin-moderation.model';
import { AdminReportedListingsPageComponent } from './admin-reported-listings-page.component';

const PAGE: ReportedListingsPage = {
  items: [
    {
      bienId: 55,
      reference: 'AN-0055',
      titre: 'Appartement Liège centre',
      localite: 'Liège',
      codePostal: '4000',
      imageUrl: '/images/properties/demo/appartement.png',
      annonceurNom: 'Immo Meuse',
      typeAnnonceur: 'agence',
      motifPrincipal: 'MISLEADING_CONTENT',
      nombreSignalements: 2,
      priorite: 'haute',
      dernierSignalementUtc: '2026-12-10T10:00:00Z',
      statut: 'a_examiner',
      prix: 250000,
      decision: null,
    },
  ],
  totalCount: 1,
  page: 1,
  pageSize: 10,
  totalPages: 1,
  compteurs: { aExaminer: 1, retirees: 0 },
};

describe('AdminReportedListingsPageComponent', () => {
  let fixture: ComponentFixture<AdminReportedListingsPageComponent>;
  let router: Router;
  let api: { getReportedListings: ReturnType<typeof vi.fn> };

  const el = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    api = { getReportedListings: vi.fn(() => of(PAGE)) };

    await TestBed.configureTestingModule({
      imports: [AdminReportedListingsPageComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AdminModerationApiService, useValue: api },
      ],
    }).compileComponents();

    router = TestBed.inject(Router);
    fixture = TestBed.createComponent(AdminReportedListingsPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('résout l’URL relative de la vignette via l’origine de l’API (évite le 404)', () => {
    const img = el().querySelector<HTMLImageElement>('.admin-listings__thumb');
    expect(img).not.toBeNull();
    expect(img?.getAttribute('src')).toBe(
      `${environment.apiUrl}/images/properties/demo/appartement.png`,
    );
  });

  it('rend chaque ligne cliquable et accessible par lien vers la page du bien sans bloquer Examiner', () => {
    const link = el().querySelector<HTMLAnchorElement>('.admin-listings__listing-link');
    expect(link?.getAttribute('href')).toBe('/properties/55');

    const navSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const cell = el().querySelector<HTMLElement>('.admin-listings__cell--date')!;
    cell.click();
    expect(navSpy).toHaveBeenCalledWith(['/properties', 55]);

    navSpy.mockClear();
    el().querySelector<HTMLButtonElement>('.admin-listings__examine-btn')!.click();
    expect(navSpy).not.toHaveBeenCalled();
    expect(fixture.componentInstance.selectedBienId()).toBe(55);
  });

  it("masque l'en-tête en mode intégré et ne crée pas de lien vers l'éditeur pour une annonce retirée", async () => {
    fixture.componentRef.setInput('embedded', true);
    api.getReportedListings.mockReturnValue(
      of({
        ...PAGE,
        items: [{ ...PAGE.items[0], statut: 'retiree' }],
      }),
    );
    fixture.componentInstance.retry();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(el().querySelector('.admin-listings__header')).toBeNull();
    expect(el().querySelectorAll('.admin-listings__listing-link')).toHaveLength(0);
    expect(el().querySelectorAll('a[href*="/publier-un-bien"]')).toHaveLength(0);
  });
});
