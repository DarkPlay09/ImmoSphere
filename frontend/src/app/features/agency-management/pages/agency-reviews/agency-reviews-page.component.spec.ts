import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { AgencyProfileStore } from '../../data-access/agency-profile.store';
import { AgencyReviewsService } from '../../data-access/agency-reviews.service';
import { AgencyReview, AgencyReviewsPage } from '../../models/agency-reviews.model';
import { AgencyReviewsPageComponent, REVIEWS_SEARCH_DEBOUNCE_MS } from './agency-reviews-page.component';
import {
  GAUGE_CIRCUMFERENCE,
  agencyReplyInitial,
  distributionRows,
  emptyStateKeys,
  gaugeDashOffset,
  replyErrorKey,
  reviewInitials,
  saleKey,
} from './agency-reviews-view';

const ANSWERED_REVIEW: AgencyReview = {
  id: 7,
  authorName: 'Marie D.',
  rating: 5,
  comment: 'Vente rapide et suivi impeccable.',
  publishedAt: '2026-10-01T09:30:00Z',
  sale: { propertyType: 'APPARTEMENT', locality: 'Namur' },
  reply: {
    text: 'Merci Marie pour votre confiance !',
    authorName: 'Immo Meuse',
    publishedAt: '2026-10-03T10:00:00Z',
    updatedAt: null,
  },
};

const PENDING_REVIEW: AgencyReview = {
  id: 6,
  authorName: 'Lucas P.',
  rating: 3,
  comment: 'Suivi correct.',
  publishedAt: '2026-09-15T09:30:00Z',
  sale: null,
  reply: null,
};

const pageOf = (reviews: AgencyReview[], overrides: Partial<AgencyReviewsPage> = {}): AgencyReviewsPage => ({
  averageRating: 4,
  reviewCount: 2,
  ratingDistribution: [
    { rating: 5, count: 1 },
    { rating: 4, count: 0 },
    { rating: 3, count: 1 },
    { rating: 2, count: 0 },
    { rating: 1, count: 0 },
  ],
  answeredCount: 1,
  unansweredCount: 1,
  responseRate: 50,
  page: 1,
  pageSize: 10,
  resultCount: reviews.length,
  reviews,
  ...overrides,
});

describe('AgencyReviewsPageComponent', () => {
  let fixture: ComponentFixture<AgencyReviewsPageComponent>;
  let api: {
    getReviews: ReturnType<typeof vi.fn>;
    publishReply: ReturnType<typeof vi.fn>;
    updateReply: ReturnType<typeof vi.fn>;
    reportReview: ReturnType<typeof vi.fn>;
  };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const cards = (): HTMLElement[] => Array.from(element().querySelectorAll<HTMLElement>('app-agency-review-card'));
  const tabs = (): HTMLButtonElement[] =>
    Array.from(element().querySelectorAll<HTMLButtonElement>('.agency-reviews__tab'));
  const render = async (): Promise<void> => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    api = {
      getReviews: vi.fn(() => of(pageOf([ANSWERED_REVIEW, PENDING_REVIEW]))),
      publishReply: vi.fn(() =>
        of({
          text: 'Merci Lucas !',
          authorName: 'Immo Meuse',
          publishedAt: '2026-12-05T10:00:00Z',
          updatedAt: null,
        }),
      ),
      updateReply: vi.fn(() =>
        of({
          text: 'Merci Marie !',
          authorName: 'Immo Meuse',
          publishedAt: '2026-10-03T10:00:00Z',
          updatedAt: '2026-12-05T10:00:00Z',
        }),
      ),
      reportReview: vi.fn(() =>
        of({
          id: 99,
          avisId: PENDING_REVIEW.id,
          motif: 'FALSE_INFORMATION',
          commentaire: 'Détail',
          reportedAt: '2026-12-05T20:00:00Z',
          status: 'EN_ATTENTE',
        }),
      ),
    };
    TestBed.configureTestingModule({
      imports: [AgencyReviewsPageComponent],
      providers: [
        provideTranslateService(),
        { provide: AgencyReviewsService, useValue: api },
        { provide: AgencyProfileStore, useValue: { profile: signal({ name: 'Immo Meuse' }) } },
        { provide: AuthSessionService, useValue: { displayName: signal('Claire Renard') } },
      ],
    });
    fixture = TestBed.createComponent(AgencyReviewsPageComponent);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('affiche la note globale, la répartition et la carte d’engagement', async () => {
    await render();

    expect(api.getReviews).toHaveBeenCalledWith('', 1, 'tous');
    expect(element().querySelector('.reviews-summary__value')?.textContent?.trim()).toBe('4,0');
    expect(element().querySelectorAll('.reviews-summary__row').length).toBe(5);
    expect(element().querySelectorAll('.reviews-summary__row--empty').length).toBe(3);
    expect(element().querySelector('.reviews-summary__gauge-value')?.textContent?.trim()).toBe('50%');
  });

  it('distingue un avis répondu d’un avis en attente de réponse', async () => {
    await render();

    expect(cards().length).toBe(2);
    expect(cards()[0].querySelector('.review-card__reply-text')?.textContent).toContain('Merci Marie');
    expect(cards()[0].querySelector('.review-card__action--edit')).not.toBeNull();
    expect(cards()[0].querySelector('.review-card__pending-badge')).toBeNull();

    expect(cards()[1].querySelector('.review-card--pending')).not.toBeNull();
    expect(cards()[1].querySelector('.review-card__pending-badge')).not.toBeNull();
    expect(cards()[1].querySelector('.review-card__action--reply')).not.toBeNull();
    expect(cards()[1].querySelector<HTMLButtonElement>('.review-card__report')?.disabled).toBe(false);
  });

  it('filtre la liste par onglet d’état avec les compteurs', async () => {
    await render();

    expect(tabs().length).toBe(3);
    expect(tabs()[0].getAttribute('aria-selected')).toBe('true');
    expect(tabs()[1].textContent).toContain('1');

    tabs()[1].click();
    await render();

    expect(api.getReviews).toHaveBeenLastCalledWith('', 1, 'sans_reponse');
    expect(tabs()[1].getAttribute('aria-selected')).toBe('true');

    tabs()[2].click();
    await render();

    expect(api.getReviews).toHaveBeenLastCalledWith('', 1, 'avec_reponse');
  });

  it('ouvre la fenêtre de réponse, publie la réponse et recharge la liste avec confirmation', async () => {
    await render();

    cards()[1].querySelector<HTMLButtonElement>('.review-card__action--reply')!.click();
    await render();

    const textarea = element().querySelector<HTMLTextAreaElement>('#agency-reply-textarea')!;
    textarea.value = 'Merci Lucas !';
    textarea.dispatchEvent(new Event('input', { bubbles: true }));
    await render();

    element().querySelector<HTMLButtonElement>('.reply-dialog__button--primary')!.click();
    await render();

    expect(api.publishReply).toHaveBeenCalledWith(PENDING_REVIEW.id, 'Merci Lucas !');
    expect(element().querySelector('app-agency-review-reply-dialog')).toBeNull();
    expect(element().querySelector('.agency-reviews__feedback')?.textContent).toContain(
      'agencyManagement.reviews.replyDialog.publishedSuccess',
    );
    expect(api.getReviews).toHaveBeenCalledTimes(2);
  });

  it('affiche l’état vide sans note quand l’agence n’a aucun avis', async () => {
    api.getReviews.mockReturnValue(
      of(
        pageOf([], {
          averageRating: null,
          reviewCount: 0,
          answeredCount: 0,
          unansweredCount: 0,
          responseRate: 0,
          ratingDistribution: pageOf([]).ratingDistribution.map((r) => ({ ...r, count: 0 })),
        }),
      ),
    );

    await render();

    expect(cards().length).toBe(0);
    expect(element().textContent).toContain('agencyManagement.reviews.empty.title');
    expect(element().textContent).toContain('agencyManagement.reviews.summary.noRating');
  });

  it('n’interroge l’API qu’après le délai de saisie, avec la recherche nettoyée', async () => {
    await render();
    vi.useFakeTimers();
    const search = element().querySelector<HTMLInputElement>('#agency-reviews-search')!;

    for (const value of ['n', 'na', ' nam ']) {
      search.value = value;
      search.dispatchEvent(new Event('input', { bubbles: true }));
    }
    expect(api.getReviews).toHaveBeenCalledTimes(1);

    vi.advanceTimersByTime(REVIEWS_SEARCH_DEBOUNCE_MS);
    fixture.detectChanges();
    TestBed.tick();

    expect(api.getReviews).toHaveBeenCalledTimes(2);
    expect(api.getReviews).toHaveBeenLastCalledWith('nam', 1, 'tous');
  });

  it('ajoute la page suivante avec « Afficher plus d’avis »', async () => {
    api.getReviews.mockReturnValueOnce(of(pageOf([ANSWERED_REVIEW], { pageSize: 1, resultCount: 2 })));
    api.getReviews.mockReturnValueOnce(of(pageOf([PENDING_REVIEW], { page: 2, pageSize: 1, resultCount: 2 })));
    await render();

    element().querySelector<HTMLButtonElement>('.agency-reviews__more')!.click();
    await render();

    expect(api.getReviews).toHaveBeenLastCalledWith('', 2, 'tous');
    expect(cards().length).toBe(2);
    expect(element().querySelector('.agency-reviews__more')).toBeNull();
  });

  it('affiche l’erreur puis recharge avec « Réessayer »', async () => {
    api.getReviews.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 500 })));

    await render();
    expect(element().textContent).toContain('agencyManagement.reviews.errors.load');

    element().querySelector<HTMLButtonElement>('.agency-reviews__error button')!.click();
    await render();

    expect(api.getReviews).toHaveBeenCalledTimes(2);
    expect(cards().length).toBe(2);
  });

  it('signale un avis, le laisse visible, passe le bouton à « Signalé » et confirme', async () => {
    await render();

    cards()[1].querySelector<HTMLButtonElement>('.review-card__report')!.click();
    await render();

    expect(element().querySelector('app-avis-report-dialog')).not.toBeNull();
    element().querySelectorAll<HTMLInputElement>('input[type="radio"]')[1].click();
    const comment = element().querySelector<HTMLTextAreaElement>('#review-report-comment')!;
    comment.value = 'Détail';
    comment.dispatchEvent(new Event('input', { bubbles: true }));
    await render();

    element().querySelector<HTMLButtonElement>('.report-dialog__button--primary')!.click();
    await render();

    expect(api.reportReview).toHaveBeenCalledWith(PENDING_REVIEW.id, {
      motif: 'FALSE_INFORMATION',
      commentaire: 'Détail',
    });
    expect(element().querySelector('app-avis-report-dialog')).toBeNull();
    expect(cards().length).toBe(2);
    const updatedReportBtn = cards()[1].querySelector<HTMLButtonElement>('.review-card__report')!;
    expect(updatedReportBtn.disabled).toBe(true);
    expect(updatedReportBtn.textContent).toContain('avis.card.reported');
    expect(element().querySelector('.agency-reviews__feedback')?.textContent).toContain(
      'agencyManagement.reviews.reportDialog.reportedSuccess',
    );
  });

  it('n’ouvre pas le formulaire et informe si l’avis est déjà signalé', async () => {
    await render();

    fixture.componentInstance.openReportDialog({ ...PENDING_REVIEW, reportedByCurrentUser: true });
    await render();

    expect(element().querySelector('app-avis-report-dialog')).toBeNull();
    expect(element().querySelector('.agency-reviews__feedback')?.textContent).toContain(
      'reviewReport.errors.AVIS_ALREADY_REPORTED',
    );
  });
});

describe('agency-reviews-view', () => {
  it('calcule les initiales de l’auteur et de l’agence', () => {
    expect(reviewInitials('Marie D.')).toBe('MD');
    expect(agencyReplyInitial('Immo Meuse')).toBe('I');
  });

  it('choisit la clé du badge selon le type du bien vendu', () => {
    expect(saleKey({ propertyType: 'APPARTEMENT', locality: null })).toBe('agencyManagement.reviews.sale.APPARTEMENT');
  });

  it('calcule le décalage SVG de la jauge d’engagement', () => {
    expect(gaugeDashOffset(0)).toBeCloseTo(GAUGE_CIRCUMFERENCE);
    expect(gaugeDashOffset(100)).toBeCloseTo(0);
    expect(gaugeDashOffset(50)).toBeCloseTo(GAUGE_CIRCUMFERENCE / 2);
  });

  it('calcule la répartition comme la page publique et marque les niveaux vides', () => {
    const rows = distributionRows(pageOf([]).ratingDistribution, 2);

    expect(rows.map((row) => row.rating)).toEqual([5, 4, 3, 2, 1]);
    expect(rows[0]).toMatchObject({
      percent: 50,
      empty: false,
      labelKey: 'agencyManagement.reviews.summary.distributionRowOne',
    });
    expect(rows[1]).toMatchObject({
      percent: 0,
      empty: true,
      labelKey: 'agencyManagement.reviews.summary.distributionRow',
    });
  });

  it('distingue l’état vide par recherche ou onglet', () => {
    expect(emptyStateKeys('  ', 'tous').title).toBe('agencyManagement.reviews.empty.title');
    expect(emptyStateKeys('  ', 'sans_reponse').title).toBe('agencyManagement.reviews.noUnanswered.title');
    expect(emptyStateKeys('  ', 'avec_reponse').title).toBe('agencyManagement.reviews.noAnswered.title');
    expect(emptyStateKeys('namur', 'sans_reponse').title).toBe('agencyManagement.reviews.noResult.title');
  });

  it('traduit les codes d’erreur stables de réponse', () => {
    const notFound = new HttpErrorResponse({ status: 404, error: { code: 'AVIS_NOT_FOUND' } });
    const conflict = new HttpErrorResponse({ status: 409, error: { code: 'AVIS_ALREADY_ANSWERED' } });
    expect(replyErrorKey(notFound)).toBe('agencyManagement.reviews.replyDialog.errors.AVIS_NOT_FOUND');
    expect(replyErrorKey(conflict)).toBe('agencyManagement.reviews.replyDialog.errors.AVIS_ALREADY_ANSWERED');
  });
});
