import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import type { ProRequestDetail } from '../../models/admin-content.model';
import { AdminProRequestDetailDialogComponent } from './admin-pro-request-detail-dialog.component';

const DETAIL: ProRequestDetail = {
  demande: {
    type: 'agence',
    reference: '12',
    demandeurPrenom: 'Antoine',
    demandeurNom: 'Laurent',
    entiteNom: 'Agence Les Jardins',
    localite: 'Liège',
    codePostal: '4000',
    dateDemandeUtc: '2026-10-18T08:42:00Z',
    statut: 'en_attente',
  },
  demandeurEmail: 'antoine@example.test',
  demandeurTelephone: '+32470123456',
  description: 'Nouvelle agence à Liège',
  numeroBce: '0712.345.678',
  justificatifs: [{ id: 5, nomFichier: 'extrait-bce.txt', typeContenu: 'text/plain', taille: 2048 }],
  decision: null,
};

describe('AdminProRequestDetailDialogComponent', () => {
  let fixture: ComponentFixture<AdminProRequestDetailDialogComponent>;
  let api: {
    getProRequest: ReturnType<typeof vi.fn>;
    getSupportingDocument: ReturnType<typeof vi.fn>;
    acceptProRequest: ReturnType<typeof vi.fn>;
    rejectProRequest: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    api = {
      getProRequest: vi.fn(() => of(DETAIL)),
      getSupportingDocument: vi.fn(() => of(new Blob(['ok'], { type: 'text/plain' }))),
      acceptProRequest: vi.fn(() => of({ statut: 'acceptee', motif: null, dateDecisionUtc: '2026-12-09T10:00:00Z' })),
      rejectProRequest: vi.fn(() =>
        of({ statut: 'refusee', motif: 'BCE invalide', dateDecisionUtc: '2026-12-09T10:00:00Z' }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [AdminProRequestDetailDialogComponent],
      providers: [provideTranslateService(), { provide: AdminContentApiService, useValue: api }],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminProRequestDetailDialogComponent);
    fixture.componentRef.setInput('type', 'agence');
    fixture.componentRef.setInput('reference', '12');
    fixture.detectChanges();
  });

  it('exige un motif et une confirmation avant de refuser une demande', () => {
    const cmp = fixture.componentInstance;
    const decidedSpy = vi.fn();
    cmp.decided.subscribe(decidedSpy);

    cmp.askReject();
    expect(cmp.actionErrorKey()).toBe('admin.proRequests.errors.reasonRequired');
    expect(cmp.pendingAction()).toBeNull();

    cmp.reason.set('  BCE invalide  ');
    cmp.askReject();
    expect(cmp.pendingAction()).toBe('reject');
    expect(api.rejectProRequest).not.toHaveBeenCalled();

    cmp.confirmDecision();
    expect(api.rejectProRequest).toHaveBeenCalledWith('agence', '12', 'BCE invalide');
    expect(decidedSpy).toHaveBeenCalledWith('refusee');
  });

  it('demande une confirmation avant d’accepter et affiche la décision en cas de conflit 409', () => {
    const cmp = fixture.componentInstance;
    const refreshedSpy = vi.fn();
    cmp.refreshed.subscribe(refreshedSpy);

    api.acceptProRequest.mockReturnValueOnce(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: {
              code: 'PRO_REQUEST_ALREADY_PROCESSED',
              decision: { statut: 'refusee', motif: 'Traitée ailleurs', dateDecisionUtc: '2026-12-09T09:00:00Z' },
            },
          }),
      ),
    );

    cmp.askAccept();
    expect(cmp.pendingAction()).toBe('accept');
    cmp.confirmDecision();

    expect(cmp.actionErrorKey()).toBe('admin.proRequests.errors.alreadyProcessed');
    expect(cmp.recordedDecision()?.motif).toBe('Traitée ailleurs');
    expect(cmp.canDecide()).toBe(false);
    expect(refreshedSpy).toHaveBeenCalledTimes(1);
  });
});
