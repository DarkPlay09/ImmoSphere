import { TestBed } from '@angular/core/testing';
import { TranslateService, provideTranslateService } from '@ngx-translate/core';

import { AgencyReview } from '../../models/agency-reviews.model';
import { formatReplyDate } from '../../pages/agency-reviews/agency-reviews-view';
import { AgencyReviewCardComponent } from './agency-review-card.component';

/** Avis de décembre 2025 auquel l'agence a répondu le 7 décembre 2026 (format exact renvoyé par l'API). */
const REVIEW: AgencyReview = {
  id: 12,
  authorName: 'John D.',
  rating: 4,
  comment: 'Good follow-up and clear explanations.',
  publishedAt: '2025-12-08T12:00:00Z',
  sale: null,
  reply: {
    text: 'Merci pour votre confiance.',
    authorName: 'Immo Meuse',
    publishedAt: '2026-12-07T21:10:36.109361Z',
    updatedAt: null,
  },
};

describe('formatReplyDate (B1)', () => {
  it('garde l’année de la réponse au format exact de l’API (microsecondes, UTC)', () => {
    expect(formatReplyDate('2026-12-07T21:10:36.109361Z', 'fr')).toBe('7 décembre 2026');
    expect(formatReplyDate('2026-12-07T21:10:36.109361Z', 'en')).toBe('7 December 2026');
    expect(formatReplyDate('pas-une-date', 'fr')).toBe('');
  });
});

describe('AgencyReviewCardComponent', () => {
  const render = (review: AgencyReview) => {
    TestBed.configureTestingModule({
      imports: [AgencyReviewCardComponent],
      providers: [provideTranslateService()],
    });
    TestBed.inject(TranslateService).use('fr');
    const fixture = TestBed.createComponent(AgencyReviewCardComponent);
    fixture.componentRef.setInput('review', review);
    fixture.detectChanges();
    return fixture;
  };

  it('date la réponse officielle avec sa propre date, pas avec celle de l’avis (B1)', () => {
    const fixture = render(REVIEW);

    expect(fixture.componentInstance.replyDate()).toBe('7 décembre 2026');
    const time = (fixture.nativeElement as HTMLElement).querySelector('.review-card__reply-date');
    expect(time?.getAttribute('datetime')).toBe('2026-12-07T21:10:36.109361Z');
  });

  it('affiche la date de modification quand la réponse a été modifiée', () => {
    const fixture = render({
      ...REVIEW,
      reply: { ...REVIEW.reply!, updatedAt: '2027-01-03T08:00:00Z' },
    });

    expect(fixture.componentInstance.replyWasEdited()).toBe(true);
    expect(fixture.componentInstance.replyDate()).toBe('3 janvier 2027');
  });
});
