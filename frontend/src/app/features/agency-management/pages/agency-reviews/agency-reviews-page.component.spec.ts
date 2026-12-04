import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AgencyReviewsService } from '../../data-access/agency-reviews.service';
import { AgencyReview, AgencyReviewsPage } from '../../models/agency-reviews.model';
import { AgencyReviewsPageComponent, REVIEWS_SEARCH_DEBOUNCE_MS } from './agency-reviews-page.component';
import { distributionRows, emptyStateKeys, reviewInitials, saleKey } from './agency-reviews-view';

const SOLD_REVIEW: AgencyReview = {
  id: 7,
  authorName: 'Marie D.',
  rating: 5,
  comment: 'Vente rapide et suivi impeccable.',
  publishedAt: '2026-10-01T09:30:00Z',
  sale: { propertyType: 'APPARTEMENT', locality: 'Namur' },
};

const REVIEW: AgencyReview = { ...SOLD_REVIEW, id: 6, authorName: 'Lucas P.', rating: 3, sale: null };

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
  page: 1,
  pageSize: 10,
  resultCount: reviews.length,
  reviews,
  ...overrides,
});

describe('AgencyReviewsPageComponent', () => {
  let fixture: ComponentFixture<AgencyReviewsPageComponent>;
  let api: { getReviews: ReturnType<typeof vi.fn> };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const cards = (): HTMLElement[] => Array.from(element().querySelectorAll<HTMLElement>('app-agency-review-card'));
  const render = async (): Promise<void> => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    api = { getReviews: vi.fn(() => of(pageOf([SOLD_REVIEW, REVIEW]))) };
    TestBed.configureTestingModule({
      imports: [AgencyReviewsPageComponent],
      providers: [provideTranslateService(), { provide: AgencyReviewsService, useValue: api }],
    });
    fixture = TestBed.createComponent(AgencyReviewsPageComponent);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('affiche la note globale et la répartition des 5 niveaux', async () => {
    await render();

    expect(api.getReviews).toHaveBeenCalledWith('', 1);
    expect(element().querySelector('.reviews-summary__value')?.textContent?.trim()).toBe('4,0');
    expect(element().querySelectorAll('.reviews-summary__row').length).toBe(5);
    expect(element().querySelectorAll('.reviews-summary__row--empty').length).toBe(3);
  });

  it('affiche un avis par carte, avec le badge de vente seulement pour un avis lié à une vente', async () => {
    await render();

    expect(cards().length).toBe(2);
    expect(cards()[0].querySelector('.review-card__author')?.textContent).toContain('Marie D.');
    expect(cards()[0].querySelector('.review-card__sale')?.textContent).toContain('Namur');
    expect(cards()[1].querySelector('.review-card__sale')).toBeNull();
    expect(cards()[1].querySelector('.review-card__report')?.getAttribute('aria-disabled')).toBe('true');
  });

  it('affiche l’état vide sans note quand l’agence n’a aucun avis', async () => {
    api.getReviews.mockReturnValue(
      of(pageOf([], { averageRating: null, reviewCount: 0, ratingDistribution: pageOf([]).ratingDistribution.map((r) => ({ ...r, count: 0 })) })),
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
    expect(api.getReviews).toHaveBeenLastCalledWith('nam', 1);
  });

  it('ajoute la page suivante avec « Afficher plus d’avis »', async () => {
    api.getReviews.mockReturnValueOnce(of(pageOf([SOLD_REVIEW], { pageSize: 1, resultCount: 2 })));
    api.getReviews.mockReturnValueOnce(of(pageOf([REVIEW], { page: 2, pageSize: 1, resultCount: 2 })));
    await render();

    element().querySelector<HTMLButtonElement>('.agency-reviews__more')!.click();
    await render();

    expect(api.getReviews).toHaveBeenLastCalledWith('', 2);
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
});

describe('agency-reviews-view', () => {
  it('calcule les initiales de l’auteur affiché', () => {
    expect(reviewInitials('Marie D.')).toBe('MD');
  });

  it('choisit la clé du badge selon le type du bien vendu', () => {
    expect(saleKey({ propertyType: 'APPARTEMENT', locality: null })).toBe('agencyManagement.reviews.sale.APPARTEMENT');
  });

  it('calcule la répartition comme la page publique et marque les niveaux vides', () => {
    const rows = distributionRows(pageOf([]).ratingDistribution, 2);

    expect(rows.map((row) => row.rating)).toEqual([5, 4, 3, 2, 1]);
    expect(rows[0]).toMatchObject({ percent: 50, empty: false, labelKey: 'agencyManagement.reviews.summary.distributionRowOne' });
    expect(rows[1]).toMatchObject({ percent: 0, empty: true, labelKey: 'agencyManagement.reviews.summary.distributionRow' });
  });

  it('distingue l’agence sans avis de la recherche sans résultat', () => {
    expect(emptyStateKeys('  ').title).toBe('agencyManagement.reviews.empty.title');
    expect(emptyStateKeys('namur').title).toBe('agencyManagement.reviews.noResult.title');
  });
});
