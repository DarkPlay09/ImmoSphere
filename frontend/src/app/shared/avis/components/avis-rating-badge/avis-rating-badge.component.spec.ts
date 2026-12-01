import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslateService, provideTranslateService } from '@ngx-translate/core';

import { AvisSummary } from '../../models/avis.model';
import { AvisRatingBadgeComponent } from './avis-rating-badge.component';

describe('AvisRatingBadgeComponent', () => {
  let fixture: ComponentFixture<AvisRatingBadgeComponent>;

  const summary: AvisSummary = {
    averageRating: 4.7,
    reviewCount: 48,
    ratingDistribution: [],
  };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const text = (selector: string): string | undefined => element().querySelector(selector)?.textContent?.trim();

  const render = (value: AvisSummary): void => {
    fixture.componentRef.setInput('summary', value);
    fixture.detectChanges();
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AvisRatingBadgeComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', {
      avis: {
        stars: { label: 'Note de {{rating}} sur 5' },
        badge: { reviews: '{{count}} avis clients vérifiés', reviewsOne: '1 avis client vérifié' },
      },
    });
    translate.use('fr');

    fixture = TestBed.createComponent(AvisRatingBadgeComponent);
    render(summary);
  });

  it('affiche la note sur 5 au format de la langue', () => {
    expect(text('.avis-rating-badge__average')).toBe('4,7');
    expect(text('.avis-rating-badge__max')).toBe('/ 5');
  });

  it('annonce la note une seule fois, par le nom accessible des étoiles', () => {
    expect(element().querySelector('.avis-rating-badge__value')?.getAttribute('aria-hidden')).toBe('true');
    expect(element().querySelector('.avis-stars')?.getAttribute('aria-label')).toBe('Note de 4,7 sur 5');
  });

  it('affiche le nombre d’avis au pluriel, puis au singulier', () => {
    expect(text('.avis-rating-badge__count')).toBe('48 avis clients vérifiés');

    render({ ...summary, reviewCount: 1 });

    expect(text('.avis-rating-badge__count')).toBe('1 avis client vérifié');
  });

  it('indique l’absence de note sans afficher d’étoiles', () => {
    render({ averageRating: null, reviewCount: 0, ratingDistribution: [] });

    expect(text('.avis-rating-badge__no-rating')).toBe('avis.badge.noRating');
    expect(element().querySelector('app-avis-stars')).toBeNull();
    expect(element().querySelector('.avis-rating-badge__average')).toBeNull();
  });
});
