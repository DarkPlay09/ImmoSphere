import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AgencyReviewsService } from '../../data-access/agency-reviews.service';
import { AgencyReview } from '../../models/agency-reviews.model';
import { AgencyReviewReplyDialogComponent } from './agency-review-reply-dialog.component';

const PENDING_REVIEW: AgencyReview = {
  id: 12,
  authorName: 'Alexandre R.',
  rating: 4,
  comment: 'Visite ponctuelle et dossier complet.',
  publishedAt: '2026-10-10T10:00:00Z',
  sale: { propertyType: 'MAISON', locality: 'Liège' },
  reply: null,
};

const ANSWERED_REVIEW: AgencyReview = {
  ...PENDING_REVIEW,
  id: 15,
  reply: {
    text: 'Réponse existante.',
    authorName: 'Immo Meuse',
    publishedAt: '2026-10-12T10:00:00Z',
    updatedAt: null,
  },
};

describe('AgencyReviewReplyDialogComponent', () => {
  let fixture: ComponentFixture<AgencyReviewReplyDialogComponent>;
  let api: {
    publishReply: ReturnType<typeof vi.fn>;
    updateReply: ReturnType<typeof vi.fn>;
  };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const setup = (review: AgencyReview): AgencyReviewReplyDialogComponent => {
    fixture = TestBed.createComponent(AgencyReviewReplyDialogComponent);
    fixture.componentRef.setInput('review', review);
    fixture.componentRef.setInput('agencyName', 'Immo Meuse');
    fixture.componentRef.setInput('managerName', 'Claire Renard');
    fixture.detectChanges();
    return fixture.componentInstance;
  };

  beforeEach(() => {
    api = {
      publishReply: vi.fn(() =>
        of({
          text: 'Merci Alexandre !',
          authorName: 'Immo Meuse',
          publishedAt: '2026-12-05T10:00:00Z',
          updatedAt: null,
        }),
      ),
      updateReply: vi.fn(() =>
        of({
          text: 'Réponse modifiée.',
          authorName: 'Immo Meuse',
          publishedAt: '2026-10-12T10:00:00Z',
          updatedAt: '2026-12-05T10:00:00Z',
        }),
      ),
    };
    TestBed.configureTestingModule({
      imports: [AgencyReviewReplyDialogComponent],
      providers: [provideTranslateService(), { provide: AgencyReviewsService, useValue: api }],
    });
  });

  it('préremplit la réponse en mode modification et appelle PUT', () => {
    const component = setup(ANSWERED_REVIEW);
    const saved = vi.fn();
    component.saved.subscribe(saved);

    const textarea = element().querySelector<HTMLTextAreaElement>('#agency-reply-textarea')!;
    expect(textarea.value).toBe('Réponse existante.');

    textarea.value = 'Réponse modifiée.';
    textarea.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();

    element().querySelector<HTMLButtonElement>('.reply-dialog__button--primary')!.click();
    fixture.detectChanges();

    expect(api.updateReply).toHaveBeenCalledWith(ANSWERED_REVIEW.id, 'Réponse modifiée.');
    expect(saved).toHaveBeenCalledWith(expect.objectContaining({ mode: 'edit' }));
  });

  it('remplace le formulaire par « avis indisponible » sur une 404 AVIS_NOT_FOUND et prévient le parent', () => {
    api.publishReply.mockReturnValueOnce(
      throwError(() => new HttpErrorResponse({ status: 404, error: { code: 'AVIS_NOT_FOUND' } })),
    );
    const component = setup(PENDING_REVIEW);
    const unavailable = vi.fn();
    component.unavailable.subscribe(unavailable);

    const textarea = element().querySelector<HTMLTextAreaElement>('#agency-reply-textarea')!;
    textarea.value = 'Merci beaucoup.';
    textarea.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();

    element().querySelector<HTMLButtonElement>('.reply-dialog__button--primary')!.click();
    fixture.detectChanges();

    expect(unavailable).toHaveBeenCalledTimes(1);
    expect(element().querySelector('#agency-reply-textarea')).toBeNull();
    expect(element().textContent).toContain('agencyManagement.reviews.replyDialog.errors.AVIS_NOT_FOUND');
  });

  it('affiche le conflit 409 AVIS_ALREADY_ANSWERED et demande le rechargement', () => {
    api.publishReply.mockReturnValueOnce(
      throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'AVIS_ALREADY_ANSWERED' } })),
    );
    const component = setup(PENDING_REVIEW);
    const conflict = vi.fn();
    component.conflict.subscribe(conflict);

    const textarea = element().querySelector<HTMLTextAreaElement>('#agency-reply-textarea')!;
    textarea.value = 'Merci beaucoup.';
    textarea.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();

    element().querySelector<HTMLButtonElement>('.reply-dialog__button--primary')!.click();
    fixture.detectChanges();

    expect(conflict).toHaveBeenCalledTimes(1);
    expect(element().textContent).toContain('agencyManagement.reviews.replyDialog.errors.AVIS_ALREADY_ANSWERED');
  });
});
