import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Route, convertToParamMap, provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { Observable, of, throwError } from 'rxjs';

import { routes } from '../../../../app.routes';
import { buildAvisPage } from '../../../../shared/avis/data/avis-mock-page';
import { MOCK_AVIS_SEVERAL_PAGES } from '../../../../shared/avis/data/avis.mock';
import { Avis, AvisPage } from '../../../../shared/avis/models/avis.model';
import { AVIS_PAGE_SIZE, AvisService } from '../../../../shared/avis/services/avis.service';
import { PropertySellerReviewsComponent } from './property-seller-reviews.component';

describe('PropertySellerReviewsComponent', () => {
  let fixture: ComponentFixture<PropertySellerReviewsComponent>;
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
      imports: [PropertySellerReviewsComponent],
      providers: [
        provideTranslateService(),
        provideRouter([]),
        { provide: AvisService, useValue: { getByBien } },
        { provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ id: '2' })) } },
      ],
    });
    fixture = TestBed.createComponent(PropertySellerReviewsComponent);
    fixture.detectChanges();
  };

  beforeEach(() => {
    reviews = MOCK_AVIS_SEVERAL_PAGES;
    fail = false;
  });

  it('est accessible par la route lazy /properties/:id/avis', async () => {
    const layout = routes.find((route) => route.path === '' && route.children);
    const route = layout?.children?.find((child: Route) => child.path === 'properties/:id/avis');

    expect(await route?.loadComponent?.()).toBe(PropertySellerReviewsComponent);
  });

  // UC9 : tous les avis du vendeur, avec la note, la répartition et « Voir plus d'avis ».
  it('affiche la note, la répartition et les avis du vendeur, puis la page suivante', () => {
    render();

    expect(getByBien).toHaveBeenCalledWith(2, 1);
    expect(element().querySelector('app-avis-summary')).not.toBeNull();
    expect(element().querySelectorAll('app-avis-card')).toHaveLength(AVIS_PAGE_SIZE);
    expect(element().querySelector('a.seller-reviews__back')?.getAttribute('href')).toBe('/properties/2');

    element().querySelector<HTMLButtonElement>('.avis-list__more')!.click();
    fixture.detectChanges();

    expect(getByBien).toHaveBeenLastCalledWith(2, 2);
    expect(element().querySelectorAll('app-avis-card')).toHaveLength(MOCK_AVIS_SEVERAL_PAGES.length);
  });

  it('affiche les messages propres au vendeur quand il n’a aucun avis', () => {
    reviews = [];
    render();

    expect(text('.avis-summary__no-rating')).toBe('avis.seller.noRating');
    expect(text('.avis-list__empty')).toBe('avis.seller.empty');
  });

  it('affiche une erreur claire et recharge avec « Réessayer »', () => {
    fail = true;
    render();
    expect(text('.seller-reviews__error p')).toBe('avis.section.loadError');

    fail = false;
    element().querySelector<HTMLButtonElement>('.seller-reviews__retry')!.click();
    fixture.detectChanges();

    expect(getByBien).toHaveBeenCalledTimes(2);
    expect(element().querySelector('app-avis-summary')).not.toBeNull();
  });
});
