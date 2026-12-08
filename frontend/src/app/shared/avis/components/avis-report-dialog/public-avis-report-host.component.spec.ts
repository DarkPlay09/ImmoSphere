import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AuthSessionService } from '../../../../features/auth/data-access/auth-session.service';
import { Avis } from '../../models/avis.model';
import { AvisService } from '../../services/avis.service';
import { PublicAvisReportHostComponent } from './public-avis-report-host.component';

const SAMPLE_AVIS: Avis = {
  id: 18,
  authorName: 'Paul B.',
  rating: 2,
  comment: 'Avis contesté.',
  publishedAt: '2026-08-12T10:00:00Z',
};

describe('PublicAvisReportHostComponent', () => {
  let fixture: ComponentFixture<PublicAvisReportHostComponent>;
  let isAuthenticated: ReturnType<typeof signal<boolean>>;
  let navigateSpy: ReturnType<typeof vi.fn>;
  let reportSpy: ReturnType<typeof vi.fn>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    isAuthenticated = signal(false);
    navigateSpy = vi.fn(() => Promise.resolve(true));
    reportSpy = vi.fn(() =>
      of({
        id: 1,
        avisId: SAMPLE_AVIS.id,
        motif: 'SPAM',
        commentaire: null,
        reportedAt: '2026-12-05T20:00:00Z',
        status: 'EN_ATTENTE',
      }),
    );

    await TestBed.configureTestingModule({
      imports: [PublicAvisReportHostComponent],
      providers: [
        provideTranslateService(),
        { provide: AuthSessionService, useValue: { isAuthenticated } },
        { provide: Router, useValue: { url: '/agencies/5', navigate: navigateSpy } },
        { provide: AvisService, useValue: { reportReview: reportSpy } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PublicAvisReportHostComponent);
    fixture.detectChanges();
  });

  it('redirige un utilisateur non connecté vers la connexion avec returnUrl', () => {
    fixture.componentInstance.openFor(SAMPLE_AVIS);
    fixture.detectChanges();

    expect(navigateSpy).toHaveBeenCalledWith(['/login'], { queryParams: { returnUrl: '/agencies/5' } });
    expect(element().querySelector('app-avis-report-dialog')).toBeNull();
  });

  it('ouvre la fenêtre pour un utilisateur connecté, envoie le signalement et annonce la confirmation', () => {
    isAuthenticated.set(true);
    const reportedIds: number[] = [];
    fixture.componentInstance.reported.subscribe((id) => reportedIds.push(id));

    fixture.componentInstance.openFor(SAMPLE_AVIS);
    fixture.detectChanges();

    expect(element().querySelector('app-avis-report-dialog')).not.toBeNull();
    element().querySelectorAll<HTMLInputElement>('input[type="radio"]')[2].click();
    fixture.detectChanges();
    element().querySelector<HTMLButtonElement>('.report-dialog__button--primary')!.click();
    fixture.detectChanges();

    expect(reportSpy).toHaveBeenCalledWith(SAMPLE_AVIS.id, { motif: 'SPAM', commentaire: null });
    expect(reportedIds).toEqual([SAMPLE_AVIS.id]);
    expect(element().querySelector('app-avis-report-dialog')).toBeNull();
    expect(element().querySelector('.avis-report-feedback')?.textContent).toContain('reviewReport.success');
  });

  it('refuse d’ouvrir le formulaire si l’avis est déjà signalé', () => {
    isAuthenticated.set(true);
    fixture.componentInstance.openFor({ ...SAMPLE_AVIS, reportedByCurrentUser: true });
    fixture.detectChanges();

    expect(element().querySelector('app-avis-report-dialog')).toBeNull();
    expect(element().querySelector('.avis-report-feedback')?.textContent).toContain(
      'reviewReport.errors.AVIS_ALREADY_REPORTED',
    );
  });
});
