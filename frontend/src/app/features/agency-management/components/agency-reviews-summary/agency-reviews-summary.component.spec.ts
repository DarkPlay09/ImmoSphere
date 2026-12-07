import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { AgencyReviewsPage } from '../../models/agency-reviews.model';
import { AgencyReviewsSummaryComponent } from './agency-reviews-summary.component';

const SUMMARY: AgencyReviewsPage = {
  averageRating: 4.5,
  reviewCount: 2,
  ratingDistribution: [5, 4, 3, 2, 1].map((rating) => ({ rating, count: rating >= 4 ? 1 : 0 })),
  answeredCount: 1,
  unansweredCount: 1,
  responseRate: 50,
  page: 1,
  pageSize: 10,
  resultCount: 2,
  reviews: [],
};

/** Règles CSS des media queries chargées dans la page, à plat. */
function mediaRules(): CSSStyleRule[] {
  return Array.from(document.styleSheets)
    .flatMap((sheet) => Array.from(sheet.cssRules))
    .filter((rule): rule is CSSMediaRule => rule instanceof CSSMediaRule)
    .flatMap((media) => Array.from(media.cssRules))
    .filter((rule): rule is CSSStyleRule => rule instanceof CSSStyleRule);
}

describe('AgencyReviewsSummaryComponent', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AgencyReviewsSummaryComponent],
      providers: [provideTranslateService()],
    });
  });

  it('affiche la note globale avant la répartition, sans réordonner les cartes sur mobile (I6)', () => {
    const fixture = TestBed.createComponent(AgencyReviewsSummaryComponent);
    fixture.componentRef.setInput('summary', SUMMARY);
    fixture.detectChanges();

    const cards = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('.reviews-summary__card'));
    expect(cards[0].classList).toContain('reviews-summary__score');
    expect(cards[1].classList).toContain('reviews-summary__distribution');

    const summaryRules = mediaRules().filter((rule) => rule.selectorText.includes('reviews-summary__'));
    expect(summaryRules.length).toBeGreaterThan(0);
    expect(summaryRules.filter((rule) => rule.style.order !== '')).toEqual([]);
  });
});
