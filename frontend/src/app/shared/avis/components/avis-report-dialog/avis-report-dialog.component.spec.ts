import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { Observable, of, throwError } from 'rxjs';

import {
  AVIS_REPORT_COMMENT_MAX_LENGTH,
  AvisReportRequest,
  AvisReportResponse,
  AvisReportTarget,
} from '../../models/avis-report.model';
import { AvisReportDialogComponent } from './avis-report-dialog.component';

const TARGET_REVIEW: AvisReportTarget = {
  id: 42,
  authorName: 'Marie D.',
  rating: 2,
  comment: 'Propos discutables.',
  publishedAt: '2026-10-01T09:30:00Z',
};

const REPORT_RESPONSE: AvisReportResponse = {
  id: 9,
  avisId: 42,
  motif: 'SPAM',
  commentaire: 'Publicité.',
  reportedAt: '2026-12-05T20:00:00Z',
  status: 'EN_ATTENTE',
};

describe('AvisReportDialogComponent', () => {
  let fixture: ComponentFixture<AvisReportDialogComponent>;
  let submitSpy: ReturnType<typeof vi.fn<(request: AvisReportRequest) => Observable<AvisReportResponse>>>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const radios = (): HTMLInputElement[] =>
    Array.from(element().querySelectorAll<HTMLInputElement>('input[type="radio"]'));
  const textarea = (): HTMLTextAreaElement =>
    element().querySelector<HTMLTextAreaElement>('#review-report-comment')!;
  const primaryButton = (): HTMLButtonElement =>
    element().querySelector<HTMLButtonElement>('.report-dialog__button--primary')!;
  const secondaryButton = (): HTMLButtonElement =>
    element().querySelector<HTMLButtonElement>('.report-dialog__button--secondary')!;

  beforeEach(async () => {
    submitSpy = vi.fn(() => of(REPORT_RESPONSE));
    await TestBed.configureTestingModule({
      imports: [AvisReportDialogComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(AvisReportDialogComponent);
    fixture.componentRef.setInput('review', TARGET_REVIEW);
    fixture.componentRef.setInput('submitReport', submitSpy);
    fixture.detectChanges();
  });

  it('refuse l’envoi sans motif en affichant une erreur et en conservant le commentaire', () => {
    textarea().value = 'Commentaire conservé';
    textarea().dispatchEvent(new Event('input'));
    fixture.detectChanges();

    primaryButton().click();
    fixture.detectChanges();

    expect(submitSpy).not.toHaveBeenCalled();
    expect(element().querySelector('#report-dialog-reason-error')).not.toBeNull();
    expect(textarea().value).toBe('Commentaire conservé');
  });

  it('affiche le compteur et bloque un commentaire dépassant 500 caractères en conservant les saisies', () => {
    radios()[2].click();
    textarea().value = 'a'.repeat(AVIS_REPORT_COMMENT_MAX_LENGTH + 1);
    textarea().dispatchEvent(new Event('input'));
    fixture.detectChanges();

    primaryButton().click();
    fixture.detectChanges();

    expect(submitSpy).not.toHaveBeenCalled();
    expect(element().querySelector('#review-report-comment-error')).not.toBeNull();
    expect(textarea().getAttribute('aria-invalid')).toBe('true');
    expect(element().querySelector('.report-dialog__counter--error')).not.toBeNull();
  });

  it('ferme la fenêtre sur « Annuler » sans appeler l’API', () => {
    let closed = false;
    fixture.componentInstance.closed.subscribe(() => (closed = true));

    secondaryButton().click();

    expect(closed).toBe(true);
    expect(submitSpy).not.toHaveBeenCalled();
  });

  it('envoie le motif et le commentaire nettoyé puis émet `reported`', () => {
    let received: AvisReportResponse | null = null;
    fixture.componentInstance.reported.subscribe((response) => (received = response));

    radios()[2].click(); // SPAM
    textarea().value = '  Publicité.  ';
    textarea().dispatchEvent(new Event('input'));
    fixture.detectChanges();

    primaryButton().click();
    fixture.detectChanges();

    expect(submitSpy).toHaveBeenCalledWith({ motif: 'SPAM', commentaire: 'Publicité.' });
    expect(received).toEqual(REPORT_RESPONSE);
  });

  it('gère les erreurs 409 (déjà signalé), 404 (indisponible) et erreur technique avec « Réessayer »', () => {
    let alreadyCount = 0;
    let unavailableCount = 0;
    fixture.componentInstance.alreadyReported.subscribe(() => alreadyCount++);
    fixture.componentInstance.unavailable.subscribe(() => unavailableCount++);

    // 1. Erreur technique : saisie conservée + bouton Réessayer
    submitSpy.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 500 })));
    radios()[0].click();
    textarea().value = 'Détail utile';
    textarea().dispatchEvent(new Event('input'));
    fixture.detectChanges();
    primaryButton().click();
    fixture.detectChanges();

    expect(element().querySelector('.report-dialog__error app-alert')).not.toBeNull();
    expect(element().querySelector('.report-dialog__error button')).not.toBeNull();
    expect(textarea().value).toBe('Détail utile');

    // 2. 409 AVIS_ALREADY_REPORTED : message dédié et émission alreadyReported
    submitSpy.mockReturnValueOnce(
      throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'AVIS_ALREADY_REPORTED' } })),
    );
    primaryButton().click();
    fixture.detectChanges();

    expect(alreadyCount).toBe(1);
    expect(element().querySelector('.report-dialog__terminal app-alert')).not.toBeNull();

    // 3. 404 AVIS_NOT_FOUND sur une nouvelle instance
    const other = TestBed.createComponent(AvisReportDialogComponent);
    const notFoundSpy = vi.fn(() =>
      throwError(() => new HttpErrorResponse({ status: 404, error: { code: 'AVIS_NOT_FOUND' } })),
    );
    other.componentRef.setInput('review', TARGET_REVIEW);
    other.componentRef.setInput('submitReport', notFoundSpy);
    other.componentInstance.unavailable.subscribe(() => unavailableCount++);
    other.detectChanges();

    (other.nativeElement as HTMLElement).querySelector<HTMLInputElement>('input[type="radio"]')!.click();
    other.detectChanges();
    (other.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('.report-dialog__button--primary')!.click();
    other.detectChanges();

    expect(unavailableCount).toBe(1);
  });
});
