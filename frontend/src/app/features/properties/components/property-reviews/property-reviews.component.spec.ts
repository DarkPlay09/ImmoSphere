import { HttpErrorResponse } from '@angular/common/http';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { Observable, of, throwError } from 'rxjs';

import { buildAvisPage } from '../../../../shared/avis/data/avis-mock-page';
import { MOCK_AVIS_SEVERAL_PAGES } from '../../../../shared/avis/data/avis.mock';
import { Avis, AvisPage } from '../../../../shared/avis/models/avis.model';
import { AvisBienStore } from '../../../../shared/avis/services/avis-bien.store';
import { AVIS_PAGE_SIZE, AvisService } from '../../../../shared/avis/services/avis.service';
import { PropertySellerRatingComponent } from '../property-seller-rating/property-seller-rating.component';
import { PropertyReviewsComponent } from './property-reviews.component';

/** Les deux zones de la page du bien, avec un seul chargement fourni comme par `PropertyDetailComponent`. */
@Component({
  imports: [PropertyReviewsComponent, PropertySellerRatingComponent],
  providers: [AvisBienStore],
  template: `<app-property-seller-rating /><app-property-reviews [propertyId]="2" />`,
})
class PropertyPageHostComponent {}

describe('Avis du vendeur sur la page d’un bien', () => {
  let fixture: ComponentFixture<PropertyPageHostComponent>;
  let reviews: readonly Avis[];
  let fail: boolean;
  let getByBien: ReturnType<typeof vi.fn>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const text = (selector: string): string => element().querySelector(selector)?.textContent?.trim() ?? '';

  const render = (): void => {
    getByBien = vi.fn((_bienId: number, page = 1): Observable<AvisPage> =>
      fail
        ? throwError(() => new HttpErrorResponse({ status: 500 }))
        : of(buildAvisPage(reviews, page, AVIS_PAGE_SIZE)),
    );
    TestBed.configureTestingModule({
      imports: [PropertyPageHostComponent],
      providers: [provideTranslateService(), provideRouter([]), { provide: AvisService, useValue: { getByBien } }],
    });
    fixture = TestBed.createComponent(PropertyPageHostComponent);
    fixture.detectChanges();
  };

  beforeEach(() => {
    reviews = MOCK_AVIS_SEVERAL_PAGES;
    fail = false;
  });

  it('charge une seule fois les avis du vendeur du bien pour la note et la section', () => {
    render();

    expect(getByBien).toHaveBeenCalledTimes(1);
    expect(getByBien).toHaveBeenCalledWith(2, 1);
  });

  // US 9.1 : les 2 avis les plus récents du vendeur, et « Voir les x avis » vers la page de tous ses avis.
  it('affiche les 2 avis les plus récents et le lien vers tous les avis', () => {
    render();

    const cards = Array.from(element().querySelectorAll('app-avis-card'));
    expect(cards).toHaveLength(2);
    expect(cards.map((card) => card.textContent)).toEqual([
      expect.stringContaining('Auteur 12'),
      expect.stringContaining('Auteur 11'),
    ]);
    const link = element().querySelector<HTMLAnchorElement>('.reviews__all');
    expect(link?.getAttribute('href')).toBe('/properties/2/avis');
    expect(link?.textContent?.trim()).toBe('avis.seller.seeAll');
  });

  // US 9.2 : note moyenne calculée par l'API (52 / 12 = 4,3) et nombre d'avis dans « Agent du bien ».
  it('affiche la note moyenne et le nombre d’avis du vendeur dans la carte de l’agent', () => {
    render();

    expect(text('.seller-rating__value')).toBe('4,3 / 5');
    expect(text('.seller-rating__count')).toBe('avis.seller.reviews');
    expect(element().querySelector('.seller-rating app-avis-stars')).not.toBeNull();
  });

  // US 9.2 : sans avis, « aucune note n'a encore été attribuée », sans lien vers la liste.
  it('indique qu’aucune note n’a encore été attribuée quand le vendeur n’a pas d’avis', () => {
    reviews = [];
    render();

    expect(text('.seller-rating')).toBe('avis.seller.noRating');
    expect(text('.reviews__status')).toBe('avis.seller.noRating');
    expect(element().querySelector('.reviews__all')).toBeNull();
    expect(element().querySelector('app-avis-card')).toBeNull();
  });

  it('affiche une erreur avec « Réessayer » sans casser la note, puis recharge', () => {
    fail = true;
    render();

    expect(text('.reviews__error p')).toBe('avis.section.loadError');
    expect(text('.seller-rating')).toBe('avis.seller.ratingUnavailable');

    fail = false;
    element().querySelector<HTMLButtonElement>('.reviews__retry')!.click();
    fixture.detectChanges();

    expect(getByBien).toHaveBeenCalledTimes(2);
    expect(element().querySelectorAll('app-avis-card')).toHaveLength(2);
  });
});
