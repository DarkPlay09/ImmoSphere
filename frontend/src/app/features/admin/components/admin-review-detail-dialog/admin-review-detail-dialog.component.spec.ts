import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type { ReportedReviewDetail } from '../../models/admin-moderation.model';
import { AdminReviewDetailDialogComponent } from './admin-review-detail-dialog.component';

const REVIEW_DETAIL: ReportedReviewDetail = {
  avisId: 41,
  reference: 'AV-0041',
  auteurPrenom: 'Marie',
  auteurNom: 'Laurent',
  auteurEmail: 'marie@example.test',
  auteurRole: 'Client',
  estAcheteurVerifie: true,
  profilEvalueNom: 'Horizon Immo Liège',
  profilEvalueType: 'agence',
  note: 2,
  commentaire: 'Propos contestés sur la prestation.',
  datePublicationUtc: '2026-10-18T14:20:00Z',
  statut: 'a_examiner',
  nombreSignalements: 2,
  priorite: 'haute',
  decision: null,
  signalements: [
    {
      id: 1,
      motif: 'FALSE_INFORMATION',
      commentaire: 'Prix inexact',
      dateSignalementUtc: '2026-10-19T09:10:00Z',
      statut: 'EN_ATTENTE',
    },
  ],
};

describe('AdminReviewDetailDialogComponent', () => {
  let fixture: ComponentFixture<AdminReviewDetailDialogComponent>;
  let api: {
    getReportedReviewDetail: ReturnType<typeof vi.fn>;
    deleteReview: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    api = {
      getReportedReviewDetail: vi.fn(() => of(REVIEW_DETAIL)),
      deleteReview: vi.fn(() =>
        of({
          avisId: 41,
          decision: { motif: 'Propos diffamatoires', dateTraitementUtc: '2026-12-09T10:00:00Z' },
          nouvelleNoteMoyenne: 4.6,
          nouveauNombreAvis: 5,
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [AdminReviewDetailDialogComponent],
      providers: [
        provideTranslateService(),
        { provide: AdminModerationApiService, useValue: api },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminReviewDetailDialogComponent);
    fixture.componentRef.setInput('avisId', 41);
    fixture.detectChanges();
  });

  it('exige un motif et une confirmation avant de supprimer un avis et émet la nouvelle moyenne', () => {
    const cmp = fixture.componentInstance;
    const emitted: Array<{ profileName: string; avg: number | null }> = [];
    cmp.deleted.subscribe((e) => emitted.push({ profileName: e.profileName, avg: e.result.nouvelleNoteMoyenne }));

    cmp.askDeleteConfirmation();
    expect(cmp.actionErrorKey()).toBe('admin.moderation.errors.reasonRequired');

    cmp.reason.set('Propos diffamatoires');
    cmp.askDeleteConfirmation();
    expect(cmp.confirmOpen()).toBe(true);

    cmp.confirmDelete();
    expect(api.deleteReview).toHaveBeenCalledWith(41, 'Propos diffamatoires');
    expect(emitted).toEqual([{ profileName: 'Horizon Immo Liège', avg: 4.6 }]);
  });

  it('affiche la décision enregistrée si l’avis a déjà été supprimé (409)', () => {
    api.deleteReview.mockReturnValueOnce(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: {
              code: 'REVIEW_ALREADY_DELETED',
              decision: { motif: 'Déjà supprimé', dateTraitementUtc: '2026-12-09T09:00:00Z' },
            },
          }),
      ),
    );

    const cmp = fixture.componentInstance;
    cmp.reason.set('Autre motif');
    cmp.confirmDelete();

    expect(cmp.actionErrorKey()).toBe('admin.moderation.errors.reviewAlreadyDeleted');
    expect(cmp.recordedDecision()?.motif).toBe('Déjà supprimé');
  });
});
