import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { environment } from '../../../../../../environments/environments';
import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type { ReportedListingDetail } from '../../models/admin-moderation.model';
import { AdminListingDetailDialogComponent } from './admin-listing-detail-dialog.component';

const LISTING_DETAIL: ReportedListingDetail = {
  bienId: 12,
  reference: 'AN-0012',
  titre: 'Maison contemporaine avec jardin',
  description: 'Grande maison lumineuse',
  localite: 'Liège',
  codePostal: '4000',
  typeBien: 'Maison',
  typeTransaction: 'Vente',
  prix: 395000,
  imageUrl: null,
  annonceurNom: 'Marc Vandevelde',
  annonceurEmail: 'marc@example.test',
  typeAnnonceur: 'particulier',
  statut: 'a_examiner',
  nombreSignalements: 2,
  priorite: 'haute',
  decision: null,
  signalements: [
    {
      id: 1,
      motif: 'MISLEADING_CONTENT',
      commentaire: 'Surface inexacte',
      dateSignalementUtc: '2026-10-19T14:15:00Z',
      statut: 'EN_ATTENTE',
    },
  ],
};

describe('AdminListingDetailDialogComponent', () => {
  let fixture: ComponentFixture<AdminListingDetailDialogComponent>;
  let api: {
    getReportedListingDetail: ReturnType<typeof vi.fn>;
    removeListing: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    api = {
      getReportedListingDetail: vi.fn(() => of(LISTING_DETAIL)),
      removeListing: vi.fn(() => of({ motif: 'Contenu trompeur', dateTraitementUtc: '2026-12-09T10:00:00Z' })),
    };

    await TestBed.configureTestingModule({
      imports: [AdminListingDetailDialogComponent],
      providers: [
        provideTranslateService(),
        { provide: AdminModerationApiService, useValue: api },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminListingDetailDialogComponent);
    fixture.componentRef.setInput('bienId', 12);
    fixture.detectChanges();
  });

  it('exige un motif et une confirmation avant de retirer une annonce', () => {
    const cmp = fixture.componentInstance;
    cmp.askRemoveConfirmation();
    expect(cmp.actionErrorKey()).toBe('admin.moderation.errors.reasonRequired');
    expect(cmp.confirmOpen()).toBe(false);

    cmp.reason.set('Photos non conformes');
    cmp.askRemoveConfirmation();
    expect(cmp.confirmOpen()).toBe(true);
    expect(api.removeListing).not.toHaveBeenCalled();

    cmp.confirmRemove();
    expect(api.removeListing).toHaveBeenCalledWith(12, 'Photos non conformes');
  });

  it('affiche la décision enregistrée si l’annonce a déjà été retirée (409)', () => {
    api.removeListing.mockReturnValueOnce(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: {
              code: 'LISTING_ALREADY_REMOVED',
              decision: { motif: 'Déjà retirée', dateTraitementUtc: '2026-12-09T09:00:00Z' },
            },
          }),
      ),
    );

    const cmp = fixture.componentInstance;
    cmp.reason.set('Autre motif');
    cmp.confirmRemove();

    expect(cmp.actionErrorKey()).toBe('admin.moderation.errors.listingAlreadyRemoved');
    expect(cmp.recordedDecision()?.motif).toBe('Déjà retirée');
  });

  it('résout l’URL relative de l’image du bien via l’origine de l’API dans la modale', () => {
    api.getReportedListingDetail.mockReturnValueOnce(
      of({ ...LISTING_DETAIL, imageUrl: '/images/properties/demo/maison.png' }),
    );
    fixture.componentInstance.loadDetail();
    fixture.detectChanges();

    const img = (fixture.nativeElement as HTMLElement).querySelector<HTMLImageElement>(
      '.listing-detail__thumb',
    );
    expect(img?.getAttribute('src')).toBe(
      `${environment.apiUrl}/images/properties/demo/maison.png`,
    );
  });
});
