import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslateService, provideTranslateService } from '@ngx-translate/core';

import { AvisSummary } from '../../models/avis.model';
import { AvisSummaryComponent } from './avis-summary.component';

describe('AvisSummaryComponent', () => {
  let fixture: ComponentFixture<AvisSummaryComponent>;

  // Note moyenne 4,3 sur 10 avis : 6 × 5, 3 × 4, 1 × 2.
  const summary: AvisSummary = {
    averageRating: 4.3,
    reviewCount: 10,
    ratingDistribution: [
      { rating: 5, count: 6 },
      { rating: 4, count: 3 },
      { rating: 3, count: 0 },
      { rating: 2, count: 1 },
      { rating: 1, count: 0 },
    ],
  };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const text = (selector: string): string | undefined => element().querySelector(selector)?.textContent?.trim();
  const rows = (): HTMLElement[] => Array.from(element().querySelectorAll('.avis-summary__row'));

  const render = (value: AvisSummary): void => {
    fixture.componentRef.setInput('summary', value);
    fixture.detectChanges();
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AvisSummaryComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', {
      avis: {
        summary: {
          basedOn: 'Basé sur {{count}} avis clients vérifiés',
          basedOnOne: 'Basé sur 1 avis client vérifié',
          distributionRow: '{{rating}} étoiles : {{percent}} % des avis ({{count}})',
          distributionRowOne: '1 étoile : {{percent}} % des avis ({{count}})',
        },
      },
    });
    translate.use('fr');

    fixture = TestBed.createComponent(AvisSummaryComponent);
    render(summary);
  });

  it('affiche la note moyenne au format de la langue, en grandes étoiles', () => {
    expect(text('.avis-summary__average')).toBe('4,3');
    expect(element().querySelector('app-avis-stars .avis-stars--large')?.getAttribute('aria-label')).toBe(
      'avis.stars.label',
    );
  });

  it('affiche la mention de réputation correspondant à la note', () => {
    expect(text('.avis-summary__reputation')).toBe('avis.summary.reputation.veryGood');
  });

  it('affiche le nombre d’avis au pluriel, puis au singulier pour un seul avis', () => {
    expect(text('.avis-summary__count')).toBe('Basé sur 10 avis clients vérifiés');

    render({ ...summary, averageRating: 4, reviewCount: 1 });

    expect(text('.avis-summary__count')).toBe('Basé sur 1 avis client vérifié');
  });

  it('affiche les cinq niveaux de 5 à 1 avec leur pourcentage et la largeur de la barre', () => {
    expect(rows().map((row) => row.querySelector('.avis-summary__level')?.textContent?.trim())).toEqual([
      '5 star', '4 star', '3 star', '2 star', '1 star',
    ]);
    expect(rows().map((row) => row.querySelector('.avis-summary__percent')?.textContent?.trim())).toEqual([
      '60%', '30%', '0%', '10%', '0%',
    ]);
    expect(rows().map((row) => row.querySelector<HTMLElement>('.avis-summary__bar-fill')?.style.width)).toEqual([
      '60%', '30%', '0%', '10%', '0%',
    ]);
  });

  it('rend la répartition lisible par un lecteur d’écran (texte, pas seulement des barres)', () => {
    const list = element().querySelector('.avis-summary__distribution');

    expect(list?.tagName).toBe('UL');
    expect(list?.getAttribute('aria-label')).toBe('avis.summary.distributionLabel');
    expect(rows().map((row) => row.querySelector('.avis-summary__sr-only')?.textContent?.trim())).toEqual([
      '5 étoiles : 60 % des avis (6)',
      '4 étoiles : 30 % des avis (3)',
      '3 étoiles : 0 % des avis (0)',
      '2 étoiles : 10 % des avis (1)',
      '1 étoile : 0 % des avis (0)',
    ]);
    expect(rows().every((row) => row.querySelector('.avis-summary__bar')?.getAttribute('aria-hidden') === 'true')).toBe(
      true,
    );
  });

  describe('sans avis', () => {
    beforeEach(() => {
      render({
        averageRating: null,
        reviewCount: 0,
        ratingDistribution: [5, 4, 3, 2, 1].map((rating) => ({ rating, count: 0 })),
      });
    });

    it('indique qu’aucune note n’a encore été attribuée', () => {
      expect(text('.avis-summary__no-rating')).toBe('avis.summary.noRating');
    });

    it('n’affiche ni note, ni étoiles, ni réputation, ni répartition', () => {
      expect(element().querySelector('.avis-summary__average')).toBeNull();
      expect(element().querySelector('app-avis-stars')).toBeNull();
      expect(element().querySelector('.avis-summary__reputation')).toBeNull();
      expect(element().querySelector('.avis-summary__distribution')).toBeNull();
    });
  });
});
