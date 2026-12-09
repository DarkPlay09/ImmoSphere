import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type { AdminUserDetail } from '../../models/admin-moderation.model';
import { AdminUserDetailDialogComponent } from './admin-user-detail-dialog.component';

const ACTIVE_USER: AdminUserDetail = {
  id: 5,
  prenom: 'Lucas',
  nom: 'Martin',
  email: 'lucas@example.test',
  telephone: null,
  typeCompte: 'client',
  roles: ['Client'],
  estAdministrateur: false,
  peutModerer: true,
  estVerifie: false,
  agenceNom: null,
  dateInscriptionUtc: '2026-09-12T08:00:00Z',
  statutCompte: 'actif',
  suspensionActive: null,
  signalements: [
    {
      id: 1,
      motif: 'SPAM',
      commentaire: 'Sollicitations répétées',
      dateSignalementUtc: '2026-10-19T14:15:00Z',
      statut: 'EN_ATTENTE',
    },
  ],
  avertissements: [],
  historiqueSuspensions: [],
};

describe('AdminUserDetailDialogComponent', () => {
  let fixture: ComponentFixture<AdminUserDetailDialogComponent>;
  let api: {
    getUserDetail: ReturnType<typeof vi.fn>;
    warnUser: ReturnType<typeof vi.fn>;
    suspendUser: ReturnType<typeof vi.fn>;
    reactivateUser: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    api = {
      getUserDetail: vi.fn(() => of(ACTIVE_USER)),
      warnUser: vi.fn(() => of({ id: 1, message: 'Attention', dateEnvoiUtc: '2026-12-09T10:00:00Z' })),
      suspendUser: vi.fn(() =>
        of({
          id: 2,
          type: 'TEMPORAIRE',
          motif: 'Spam répété',
          dateDebutUtc: '2026-12-09T10:00:00Z',
          dateFinUtc: '2026-12-16T10:00:00Z',
        }),
      ),
      reactivateUser: vi.fn(() => of(void 0)),
    };

    await TestBed.configureTestingModule({
      imports: [AdminUserDetailDialogComponent],
      providers: [
        provideTranslateService(),
        { provide: AdminModerationApiService, useValue: api },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminUserDetailDialogComponent);
    fixture.componentRef.setInput('userId', 5);
    fixture.detectChanges();
  });

  it('exige un motif et une confirmation explicite avant de suspendre un utilisateur', () => {
    const cmp = fixture.componentInstance;
    cmp.togglePanel('suspend');
    cmp.askSuspendConfirmation();

    expect(cmp.actionErrorKey()).toBe('admin.moderation.errors.reasonRequired');
    expect(cmp.confirmSuspendOpen()).toBe(false);

    cmp.suspensionReason.set('Spam répété');
    cmp.suspensionDays.set(7);
    cmp.askSuspendConfirmation();

    expect(cmp.confirmSuspendOpen()).toBe(true);
    expect(api.suspendUser).not.toHaveBeenCalled();

    cmp.confirmSuspend();
    expect(api.suspendUser).toHaveBeenCalledWith(5, {
      type: 'TEMPORAIRE',
      dureeJours: 7,
      motif: 'Spam répété',
    });
  });

  it('exige un message pour envoyer un avertissement', () => {
    const cmp = fixture.componentInstance;
    cmp.togglePanel('warn');
    cmp.submitWarning();
    expect(cmp.actionErrorKey()).toBe('admin.moderation.errors.warningRequired');

    cmp.warningMessage.set('Merci de respecter la charte.');
    cmp.submitWarning();
    expect(api.warnUser).toHaveBeenCalledWith(5, 'Merci de respecter la charte.');
  });
});
